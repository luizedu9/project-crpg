using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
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
/// Owns the <see cref="BattleEngine"/> and runs the turn flow (spec §6.4, §6.5): get a command (player or AI),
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
            new BattleSetup(map, content.Placements, Water: content.Water),
            new SeededDiceRoller(seed),
            toggles.Wrap(ReactionBrain.Policy(() => engine.State, playersAreAi))); // AI answers; players are asked
        var itemSprites = new ItemSprites(content.ItemSprites);
        Board.Initialize(map);
        Board.Water.SetWater(engine.State.Water);
        Board.SpawnUnits(engine.State, content.Visuals, itemSprites);
        PlayerInput.Initialize(Board.Layout);
        Hud.Initialize(engine.State, content.Portraits, content.AbilityIcons);
        Hud.EndScreen.RestartRequested += Restart;
        var player = EventPlayerFactory.CreateDefault(
            this, Board, engine.State, itemSprites, Hud.DiceTray);
        player.EventStarting += Hud.OnBattleEvent;
        var playerTurn = new PlayerTurnController(
            engine, PlayerInput, Board.Highlights, Hud, itemSprites, content.AbilityIcons, toggles);
        var context = new AiContext(engine);

        IReadOnlyList<IBattleEvent> events = engine.Start();
        while (true)
        {
            _flow.BeginPresenting();
            await player.PlayAsync(events);
            Hud.RefreshUnitInfo();
            if (engine.PendingReaction is { } reaction)
            {
                // a player unit may react (spec §3.9): the command waits until the player answers
                var use = await Hud.AskReactionAsync(reaction);
                events = Execute(engine, new ReactCommand(reaction.Reactor, use));
                continue;
            }

            ICommand command;
            switch (_flow.Decide(engine.State, playersAreAi))
            {
                case TurnFlowState.Ended:
                    GD.Print($"Battle over in round {engine.State.Round}: {engine.State.Winner} wins.");
                    Hud.ShowResult(engine.State.Winner == Faction.Player, engine.State.Round);
                    return;
                case TurnFlowState.AwaitingPlayerInput:
                    command = await playerTurn.RequestCommandAsync(engine.State.ActiveUnit!.Value);
                    break;
                default:
                    await player.PauseAsync(Settings.AiThinkSeconds);
                    command = BrainSelector.For(context.Self).ChooseNext(context);
                    break;
            }

            events = Execute(engine, command);
        }
    }

    private void Restart() => GetTree().ReloadCurrentScene();

    private static IReadOnlyList<IBattleEvent> Execute(BattleEngine engine, ICommand command)
    {
        var result = engine.Execute(command);
        return result.IsAccepted
            ? result.Events
            : throw new InvalidOperationException($"Validated command {command} was rejected: {result.Reason}.");
    }
}
