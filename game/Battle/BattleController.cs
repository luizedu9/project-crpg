using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Exploration;
using Crpg.Core.Units;
using Crpg.Game.Data;
using Crpg.Game.Input;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Events;
using Crpg.Game.Presentation.Units;
using Crpg.Game.UI;
using Godot;

namespace Crpg.Game.Battle;

/// <summary>
/// Owns the <see cref="BattleEngine"/> and runs the turn flow (PROJECT_SPEC §3.4, §3.5): get a command (player or AI),
/// execute it, present its events, decide who acts next. Contains no timing; presentation decides how long things take.
/// </summary>
public partial class BattleController : Node
{
    private readonly TurnFlow _flow = new();

    /// <summary>The board to build and animate.</summary>
    [Export] public BoardView Board { get; set; } = null!;

    /// <summary>Mouse/keyboard intents on the board.</summary>
    [Export] public BattleInput PlayerInput { get; set; } = null!;

    /// <summary>The battle HUD.</summary>
    [Export] public Hud Hud { get; set; } = null!;

    /// <summary>Seed, AI pacing and who controls the player units.</summary>
    [Export] public BattleSettings Settings { get; set; } = null!;

    /// <summary>Current flow state.</summary>
    public TurnFlowState FlowState => _flow.State;

    /// <inheritdoc />
    public override void _Ready() => _ = RunGuardedAsync();

    private async Task RunGuardedAsync()
    {
        try
        {
            await RunAsync();
        }
        catch (Exception ex)
        {
            GD.PushError($"Battle loop failed: {ex}");
        }
    }

    private async Task RunAsync()
    {
        var overrides = RunOverrides.FromCommandLine();
        var encounter = overrides.Encounter(Settings);
        var playersAreAi = overrides.PlayersAreAi ?? Settings.PlayersAreAi;
        Board.LoadMap(encounter.Map);
        var map = ContentMapper.ToGridMap(Board.Terrain);
        var content = ContentMapper.ToEncounter(encounter);
        var chosenSeed = overrides.Seed ?? Settings.Seed;
        var seed = chosenSeed != 0 ? chosenSeed : (int)(GD.Randi() & int.MaxValue);
        GD.Print($"Encounter: {encounter.Name}, seed: {seed}");
        BattleEngine engine = null!;
        var toggles = new ReactionToggles();
        engine = new BattleEngine(
            new BattleSetup(map, content.Placements, Water: content.Water, Mode: content.Mode, Ground: content.Ground),
            new SeededDiceRoller(seed),
            toggles.Wrap(ReactionBrain.Policy(() => engine.State, playersAreAi))); // AI answers; players are asked
        var itemSprites = new ItemSprites(content.ItemSprites);
        Board.Initialize(map);
        Board.Ground.SetAll(engine.State);
        Board.SpawnUnits(engine.State, content.Visuals, itemSprites);
        PlayerInput.Initialize(Board.Layout);
        Hud.Initialize(engine.State, content.Portraits, content.AbilityIcons);
        Hud.EndScreen.RestartRequested += Restart;
        Hud.MainMenuRequested += ReturnToMenu;
        var player = EventPlayerFactory.CreateDefault(
            this, Board, engine.State, itemSprites, Hud.DiceTray);
        player.EventStarting += Hud.OnBattleEvent;
        var playerTurn = new PlayerTurnController(
            engine, PlayerInput, Board.Highlights, Hud, itemSprites, content.AbilityIcons, toggles);
        var exploration = new ExplorationController(
            engine, PlayerInput, Board, Hud, itemSprites, player.PauseAsync, Settings.WorldTickSeconds);
        playerTurn.BoardTaken = () => exploration.OwnsBoard; // a hero outside the fight is being walked
        exploration.BoardReleased += playerTurn.Redraw;
        var context = new AiContext(engine);

        IReadOnlyList<IBattleEvent> events = engine.Start();
        if (engine.State.Mode == BattleMode.Exploration)
        {
            var world = EventPlayerFactory.CreateDefault(this, Board, engine.State, itemSprites, Hud.DiceTray);
            world.EventStarting += Hud.OnBattleEvent;
            _ = RunWorldClockAsync(engine, world, () => playersAreAi
                ? ExplorationBrain.ChooseNext(engine)
                : exploration.CombatTick());
        }

        while (true)
        {
            _flow.BeginPresenting();
            await player.PlayAsync(events);
            Hud.RefreshUnitInfo();
            ShowVision(engine);
            if (engine.PendingReactions is { } group)
            {
                // player units may react (Rulebook §6.1): every reaction of this moment at once; the command waits
                var taken = await Hud.AskReactionsAsync(group);
                events = Execute(engine, ReactCommand.Choose(group.Reactors[0], taken));
                continue;
            }

            ICommand command;
            switch (_flow.Decide(engine.State, playersAreAi))
            {
                case TurnFlowState.Ended:
                    GD.Print($"Battle over in round {engine.State.Round}: {engine.State.Winner} wins.");
                    Hud.ShowResult(engine.State.Winner == Faction.Player, engine.State.Round);
                    return;
                case TurnFlowState.Exploring when playersAreAi:
                    await player.PauseAsync(Settings.WorldTickSeconds);
                    command = ExplorationBrain.ChooseNext(engine)
                        ?? throw new InvalidOperationException("Exploring without a world tick.");
                    break;
                case TurnFlowState.Exploring:
                    command = await exploration.RequestCommandAsync(); // the world clock while exploring
                    break;
                case TurnFlowState.AwaitingPlayerInput:
                    exploration.Deactivate();
                    StopFollowing();
                    command = await playerTurn.RequestCommandAsync(engine.State.ActiveUnit!.Value);
                    break;
                default:
                    exploration.Deactivate();
                    StopFollowing();
                    await player.PauseAsync(Settings.AiThinkSeconds);
                    command = BrainSelector.For(context.Self).ChooseNext(context);
                    break;
            }

            events = Execute(engine, command);
        }
    }

    private void Restart() => GetTree().ReloadCurrentScene();

    private void ReturnToMenu() => GetTree().ChangeSceneToFile(BattleLaunch.MenuScenePath);

    /// <summary>
    /// The drop markers (Rulebook §8.6), the vision cones of the enemies outside combat (Rulebook §18; none in a plain battle) and, with the
    /// <see cref="BattleSettings.ShowCombatRange"/> debug option, a running fight's combat range (Rulebook §18).
    /// </summary>
    private void ShowVision(BattleEngine engine)
    {
        var state = engine.State;
        Board.Drops.SetCells(state.Drops.Select(d => d.Cell));
        Board.CombatRange.SetArea(!Settings.ShowCombatRange || state.Mode != BattleMode.Exploration
            || state.Phase != BattlePhase.InProgress
                ? []
                : CombatRange.Cells(
                    state.Map,
                    state.Units.Where(u => u.IsAlive && !u.IsObject && state.IsCombatant(u.Id)).Select(u => u.Position),
                    state.Rules.Exploration.JoinRadius));
        Board.Vision.SetCones(state.Mode != BattleMode.Exploration ? [] : state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Enemy && !state.IsCombatant(u.Id))
            .SelectMany(u => engine.GetVisionCells(u.Id)));
    }

    /// <summary>
    /// The world clock during combats (Rulebook §18): every <see cref="BattleSettings.WorldTickSeconds"/>,
    /// while a combat runs (no reaction waiting), the tick from <paramref name="nextTick"/> walks the heroes outside it
    /// and moves the patrols; it is played on <paramref name="world"/> beside the combat (a hero joining shows its
    /// initiative dice there). Exploring ticks come from the main loop instead. Ends with the battle; a failing tick is
    /// logged and the clock goes on.
    /// </summary>
    private async Task RunWorldClockAsync(BattleEngine engine, EventPlayer world, Func<WorldTickCommand?> nextTick)
    {
        while (IsInsideTree() && engine.State.Phase != BattlePhase.Ended)
        {
            try
            {
                await world.PauseAsync(Settings.WorldTickSeconds);
                if (engine.State.Phase != BattlePhase.InProgress || engine.PendingReactions is not null
                    || nextTick() is not { } tick || !engine.Validate(tick).IsValid)
                {
                    continue;
                }

                var result = engine.Execute(tick);
                if (result.IsAccepted && result.Events.Count > 0)
                {
                    await world.PlayAsync(result.Events);
                    ShowVision(engine);
                }
            }
            catch (Exception ex)
            {
                GD.PushError($"World clock tick failed (the clock goes on): {ex}");
            }
        }
    }

    private void StopFollowing() => (Board.Camera as BoardCamera)?.Follow(null);

    private static IReadOnlyList<IBattleEvent> Execute(BattleEngine engine, ICommand command)
    {
        var result = engine.Execute(command);
        return result.IsAccepted
            ? result.Events
            : throw new InvalidOperationException($"Validated command {command} was rejected: {result.Reason}.");
    }
}
