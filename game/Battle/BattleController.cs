using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Exploration;
using Crpg.Core.Grid;
using Crpg.Core.Saving;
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

    private bool _left;
    private EncounterResource? _encounter;
    private BattleEngine? _engine;
    private bool _conesShown;
    private PlayerTurnController? _playerTurn;
    private ExplorationController? _exploration;
    private CheatContext _cheatContext = new(null, null, null);
    private readonly List<string> _restoreWarnings = [];
    private Image? _menuThumbnail;

    /// <inheritdoc />
    public override void _Ready() => _ = RunGuardedAsync();

    /// <inheritdoc />
    public override void _ExitTree() => _left = true; // the world clock stops touching an engine kept by the campaign

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (Campaign.Active && !_left)
        {
            Campaign.AddPlaytime(delta); // the save's play time (PROJECT_SPEC §4.11)
        }
    }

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
        var campaign = Campaign.Active;
        var encounter = campaign
            ? GD.Load<EncounterResource>(Campaign.EncounterPath)
                ?? throw new InvalidOperationException($"Missing campaign map '{Campaign.EncounterPath}'.")
            : overrides.Encounter(Settings);
        _encounter = encounter;
        var playersAreAi = overrides.PlayersAreAi ?? Settings.PlayersAreAi;
        Board.LoadMap(encounter.Map);
        var map = ContentMapper.ToGridMap(Board.Terrain, Board.Props);
        var content = ContentMapper.ToEncounter(encounter);
        var visit = campaign ? Campaign.Visited(Campaign.EncounterPath) : null; // a map left earlier, as it was
        var saved = campaign && visit is null ? Campaign.SavedState(Campaign.EncounterPath) : null; // a loaded game's
        var toggles = visit?.Toggles ?? (saved is null ? new ReactionToggles() : ReactionToggles.From(saved.ReactionsOff));
        var setup = MapRestore.Setup(encounter, map, content, campaign);
        var engine = visit?.Engine ?? NewEngine(setup, saved, toggles, overrides, playersAreAi, encounter.Name);
        _engine = engine;
        var opening = new List<IBattleEvent>();
        if (visit is null && saved is null)
        {
            opening.AddRange(engine.Start());
        }
        else if (engine.State.Phase == BattlePhase.InProgress && engine.State.ActiveUnit is { } active)
        {
            // a combat resumed from a save: the turn order and the acting unit are shown again (PROJECT_SPEC §4.11)
            opening.AddRange([new BattleStarted(engine.State.TurnOrder), new RoundStarted(engine.State.Round),
                new TurnStarted(active)]);
        }

        if (campaign)
        {
            Campaign.Remember(Campaign.EncounterPath, new CampaignMap(engine, toggles));
            if (Campaign.Party is { } party && Campaign.Entry is { } entryId)
            {
                var entry = encounter.Entries.FirstOrDefault(e => e?.Id == entryId)
                    ?? throw new InvalidOperationException($"'{encounter.Name}' has no entry '{entryId}'.");
                opening.AddRange(engine.Arrive(
                    party, entry.Cells.Select(c => new GridPos(c.X, c.Y)).ToList(), entry.Facing));
            }

            GD.Print($"Campaign map: {encounter.Name}"
                + (visit is not null ? " (as it was left)" : saved is not null ? " (loaded)" : ""));
        }

        var itemSprites = new ItemSprites(content.ItemSprites);
        Board.Initialize(map);
        Board.Ground.SetAll(engine.State);
        Board.SpawnUnits(engine.State, content.Visuals, itemSprites);
        PlayerInput.Initialize(Board.Layout);
        Hud.Initialize(
            engine.State, new PortraitBook(content.Portraits, content.HeatPortraits), content.AbilityIcons, itemSprites.For);
        PlayerInput.Inspect = Hud.InspectCell; // right-click a unit: its sheet
        Hud.EndScreen.RestartRequested += Restart;
        Hud.MainMenuRequested += ReturnToMenu;
        if (campaign)
        {
            Hud.EnableSaving(SaveSlots.Rows, slot => SaveTo(slot, _menuThumbnail), LoadFrom);
            Hud.GearOpening += () => _menuThumbnail = CaptureThumbnail();
            ShowSaveNotices();
        }
        var player = EventPlayerFactory.CreateDefault(
            this, Board, engine.State, itemSprites, Hud.DiceTray);
        player.EventStarting += Hud.OnBattleEvent;
        player.EventStarting += e => ShowSpotting(engine, e);
        var playerTurn = new PlayerTurnController(
            engine, PlayerInput, Board.Highlights, Hud, itemSprites, content.AbilityIcons, toggles);
        var exploration = new ExplorationController(
            engine, PlayerInput, Board, Hud, itemSprites, player.PauseAsync, Settings.WorldTickSeconds);
        playerTurn.BoardTaken = () => exploration.OwnsBoard; // a hero outside the fight is being walked
        _playerTurn = playerTurn;
        _exploration = exploration;
        Hud.Cheats.Submitted += RunCheat;
        Hud.TurnOrderBar.PortraitClicked += CenterOn; // after the exploration controller's own portrait handling
        Hud.Party.PortraitClicked += CenterOn;
        exploration.BoardReleased += playerTurn.Redraw;
        var context = new AiContext(engine);
        exploration.Signs = encounter.Signs.Where(s => s is not null)
            .ToDictionary(s => new GridPos(s.Cell.X, s.Cell.Y), s => (s.Title, s.Text));
        if (campaign)
        {
            exploration.ExitLabel = cell => OpenExitAt(engine, encounter, cell)?.Label;
        }

        if (engine.State.Mode == BattleMode.Exploration)
        {
            var world = EventPlayerFactory.CreateDefault(this, Board, engine.State, itemSprites, Hud.DiceTray);
            world.EventStarting += Hud.OnBattleEvent;
            world.EventStarting += e => ShowSpotting(engine, e);
            _ = RunWorldClockAsync(engine, world, () => playersAreAi
                ? ExplorationBrain.ChooseNext(engine)
                : exploration.CombatTick());
        }

        IReadOnlyList<IBattleEvent> events = opening;
        while (true)
        {
            _flow.BeginPresenting();
            await player.PlayAsync(events);
            if (_left)
            {
                return; // the scene was left or reloaded mid-presentation (a restart, the menu); its nodes are gone
            }

            Hud.RefreshUnitInfo();
            ShowVision(engine);
            if (campaign && TravelIfOnExit(engine, encounter))
            {
                return; // the scene reloads on the next map
            }

            if (campaign)
            {
                NoticeIfCompleted(engine, encounter);
            }

            if (engine.PendingReactions is { } group)
            {
                // player units may react (Rulebook §6.1): every reaction of this moment at once; the command waits
                var taken = await Hud.AskReactionsAsync(group);
                events = Execute(engine, ReactCommand.Choose(group.Reactors[0], taken));
                continue;
            }

            if (campaign && Campaign.AutosavePending && SaveBlocker() is null)
            {
                await AutosaveAsync(); // the first moment a save is allowed after entering the map
                if (_left)
                {
                    return;
                }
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
                    if (_left)
                    {
                        return;
                    }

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

            if (_left)
            {
                return;
            }

            events = Execute(engine, command);
        }
    }

    /// <summary>
    /// A new engine for <paramref name="setup"/>, or one put back in a loaded game's <paramref name="saved"/> state
    /// (seeded; AI units react, the player is asked).
    /// </summary>
    private BattleEngine NewEngine(
        BattleSetup setup,
        SavedMap? saved,
        ReactionToggles toggles,
        RunOverrides overrides,
        bool playersAreAi,
        string name)
    {
        var chosenSeed = overrides.Seed ?? Settings.Seed;
        var seed = chosenSeed != 0 ? chosenSeed : (int)(GD.Randi() & int.MaxValue);
        GD.Print($"Encounter: {name}, seed: {seed}");
        BattleEngine engine = null!;
        var policy = toggles.Wrap(ReactionBrain.Policy(() => engine.State, playersAreAi)); // AI answers; players are asked
        if (saved is null)
        {
            engine = new BattleEngine(setup, new SeededDiceRoller(seed), policy);
            return engine;
        }

        engine = MapRestore.Restore(setup, saved.State, new SeededDiceRoller(seed), policy, _restoreWarnings);
        return engine;
    }

    /// <summary>
    /// Why the campaign can't be saved now, or null (PROJECT_SPEC §4.11): only while exploring or on a hero's turn (the
    /// state between commands; what is still being shown is already in it), with nothing waiting on a reaction.
    /// </summary>
    private string? SaveBlocker()
    {
        if (_engine is null || _encounter is null || !Campaign.Active)
        {
            return "Only a campaign can be saved.";
        }

        var state = _engine.State;
        var heroTurn = state.Phase == BattlePhase.InProgress && state.ActiveUnit is { } active
            && state.GetUnit(active).Faction == Faction.Player;
        return _engine.PendingReactions is not null || !(state.Phase == BattlePhase.Exploring || heroTurn)
            ? "Save on a hero's turn or while exploring."
            : null;
    }

    /// <summary>Saves the campaign to <paramref name="slot"/> with <paramref name="thumbnail"/>; returns why not, or null.</summary>
    private string? SaveTo(string slot, Image? thumbnail)
    {
        if (SaveBlocker() is { } blocker)
        {
            return blocker;
        }

        try
        {
            SaveSlots.Write(slot, Campaign.Save(_encounter!.Name, SaveSlots.GameVersion), thumbnail);
            GD.Print($"Saved to {SaveSlots.Title(slot)}.");
            Hud.CombatLog.Append($"Game saved ({SaveSlots.Title(slot)}).");
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            GD.PushError($"Saving failed: {ex}");
            return $"Saving failed: {ex.Message}";
        }
    }

    /// <summary>
    /// The autosave of an entered map (PROJECT_SPEC §4.11), to the next autosave slot, once the map has been drawn (its
    /// thumbnail). Headless runs never write one. Given up on after a failure (logged), never retried in a loop.
    /// </summary>
    private async Task AutosaveAsync()
    {
        Campaign.AutosaveDone();
        if (IsHeadless)
        {
            GD.Print("Autosave skipped (headless run).");
            return;
        }

        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (_left || SaveBlocker() is not null)
        {
            return;
        }

        var slot = SaveSlots.NextAuto();
        if (SaveTo(slot, CaptureThumbnail()) is { } error)
        {
            Hud.CombatLog.Append($"Autosave failed: {error}");
        }
    }

    /// <summary>The frame on screen as a slot thumbnail; null in a headless run.</summary>
    private Image? CaptureThumbnail() =>
        IsHeadless || GetViewport().GetTexture().GetImage() is not { } frame ? null : SaveSlots.Thumbnail(frame);

    private static bool IsHeadless => DisplayServer.GetName() == "headless";

    /// <summary>
    /// After a load: what changed since the save (backup used, content gone, map edits), in one notice; logged too.
    /// </summary>
    private void ShowSaveNotices()
    {
        var notices = Campaign.TakeNotices().Concat(_restoreWarnings).ToList();
        _restoreWarnings.Clear();
        if (notices.Count == 0)
        {
            return;
        }

        foreach (var notice in notices)
        {
            GD.Print($"Save notice: {notice}");
        }

        Hud.Notice.ShowText("This save was updated", string.Join("\n", notices.Select(n => $"• {n}")));
    }

    /// <summary>Loads the campaign in <paramref name="slot"/> and reloads the scene on its map; returns why not, or null.</summary>
    private string? LoadFrom(string slot)
    {
        var error = SaveSlots.LoadCampaign(slot);
        if (error is null)
        {
            GetTree().ReloadCurrentScene();
        }

        return error;
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F2 })
        {
            GetViewport().SetInputAsHandled();
            ToggleCheats();
            return;
        }

        if (!Campaign.Active || @event is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        var error = key.Keycode switch
        {
            Key.F5 => SaveTo(SaveSlots.Quick, CaptureThumbnail()) ?? "",
            Key.F9 => SaveSlots.Exists(SaveSlots.Quick) ? LoadFrom(SaveSlots.Quick) ?? "" : "There is no quicksave yet.",
            _ => null,
        };
        if (error is null)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (error.Length > 0)
        {
            Hud.Notice.ShowText(key.Keycode == Key.F5 ? "Can't save now" : "Can't load", error);
        }
    }

    /// <summary>
    /// F2 (PROJECT_SPEC §4.12): opens the cheat console on the unit under the mouse (else the acting hero or the
    /// exploring leader) and the cell under the mouse, or closes it.
    /// </summary>
    private void ToggleCheats()
    {
        if (Hud.Cheats.IsOpen)
        {
            Hud.Cheats.Close();
            return;
        }

        if (_engine is not { } engine)
        {
            return;
        }

        var self = FlowState == TurnFlowState.AwaitingPlayerInput ? engine.State.ActiveUnit
            : FlowState == TurnFlowState.Exploring || _exploration?.OwnsBoard == true ? _exploration?.Leader
            : null;
        var cell = PlayerInput.HoveredCell;
        var hovered = cell is { } c && engine.State.UnitAt(c) is { IsHidden: false } there ? there.Id : (UnitId?)null;
        _cheatContext = new CheatContext(hovered, self, cell);
        string Named(UnitId? id) => id is { } unit ? engine.State.GetUnit(unit).Definition.Name : "none";
        Hud.Cheats.Open($"Target: {Named(hovered ?? self)} · acting: {Named(self)}"
            + (cell is { } at ? $" · cell ({at.X}, {at.Y})" : ""));
    }

    /// <summary>Runs one cheat line: text is printed; a cheat is sent as the acting hero's or the world's next command.</summary>
    private void RunCheat(string line)
    {
        if (_engine is not { } engine || _playerTurn is null || _exploration is null)
        {
            return;
        }

        if (line.Equals("clear", StringComparison.OrdinalIgnoreCase))
        {
            Hud.Cheats.ClearOutput();
            return;
        }

        var parsed = CheatParser.Parse(line, _cheatContext, engine.State, ItemCatalog.Find, () => ItemCatalog.All);
        if (parsed.Reply is { Length: > 0 } reply)
        {
            Hud.Cheats.Print(reply);
        }

        if (parsed.Command is not { } command)
        {
            return;
        }

        var check = engine.Validate(command);
        if (!check.IsValid)
        {
            Hud.Cheats.Print($"Can't: {TooltipText.ForReason(check.Reason)}.");
            return;
        }

        var sent = FlowState == TurnFlowState.AwaitingPlayerInput
            ? _playerTurn.Submit(command)
            : _exploration.Submit(command);
        Hud.Cheats.Print(sent ? "Done." : "Not now: wait for a hero's turn, or explore.");
    }

    /// <summary>Restart: a campaign starts over from its first map; a single encounter reloads.</summary>
    private void Restart()
    {
        if (Campaign.Active)
        {
            Campaign.Begin(Campaign.StartedAt);
        }

        GetTree().ReloadCurrentScene();
    }

    private void ReturnToMenu()
    {
        Campaign.End();
        GetTree().ChangeSceneToFile(BattleLaunch.MenuScenePath);
    }

    /// <summary>The open exit with a cell on <paramref name="cell"/>; null = none (Rulebook §18).</summary>
    private static MapExitResource? OpenExitAt(BattleEngine engine, EncounterResource encounter, GridPos cell) =>
        OpenExits(engine, encounter).FirstOrDefault(e => e.Cells.Contains(new Vector2I(cell.X, cell.Y)));

    /// <summary>The map's exits open now: all, but those waiting for the map to be cleared while an enemy lives.</summary>
    private static IEnumerable<MapExitResource> OpenExits(BattleEngine engine, EncounterResource encounter)
    {
        var cleared = !engine.State.Units.Any(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Enemy);
        return encounter.Exits.Where(e => e is not null && (!e.OpensWhenCleared || cleared));
    }

    /// <summary>
    /// Exploring (no combat, nothing pending), a living hero on an open exit takes the whole party to the exit's map
    /// (Rulebook §18): the campaign keeps this map as it is and the scene reloads there. True when it left.
    /// </summary>
    private bool TravelIfOnExit(BattleEngine engine, EncounterResource encounter)
    {
        var state = engine.State;
        if (state.Phase != BattlePhase.Exploring || engine.PendingReactions is not null)
        {
            return false;
        }

        var heroes = state.Units.Where(u => u.Faction == Faction.Player && !u.IsObject).ToList();
        var exit = heroes.Where(h => h.IsAlive)
            .Select(h => OpenExitAt(engine, encounter, h.Position))
            .FirstOrDefault(e => e is not null);
        if (exit is null)
        {
            return false;
        }

        GD.Print($"The party travels: {exit.Label} ({exit.Target}, entry '{exit.Entry}').");
        Campaign.Travel(heroes, exit.Target, exit.Entry);
        GetTree().ReloadCurrentScene();
        return true;
    }

    /// <summary>The boss's lair cleared while exploring: the campaign is complete (told once).</summary>
    private void NoticeIfCompleted(BattleEngine engine, EncounterResource encounter)
    {
        if (!encounter.CompletesCampaign || Campaign.Completed || engine.State.Phase != BattlePhase.Exploring
            || engine.State.Units.Any(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Enemy))
        {
            return;
        }

        Campaign.Completed = true;
        GD.Print("Campaign complete.");
        Hud.Notice.ShowText(
            "Campaign complete",
            "The Stone Colossus lies in pieces and the crypt falls silent. The stairs up to the chapel are open: "
            + "walk back to the village, or leave through the Menu button.");
    }

    /// <summary>
    /// The drop markers (Rulebook §8.6), the vision cones of the enemies outside combat (Rulebook §18; only while a
    /// hero outside combat is in stealth, none in a plain battle), the sneaking heroes' crouch and, with the
    /// <see cref="BattleSettings.ShowCombatRange"/> debug option, a running fight's combat range (Rulebook §18).
    /// </summary>
    private void ShowVision(BattleEngine engine) => ShowVision(engine, null);

    /// <summary>
    /// As a spotting plays (Rulebook §18), redraws the cones from the state the spot was checked on — the patrols'
    /// steps and turns of that tick have just played — keeping the spotter's cone, though it is now in the fight, until
    /// the presentation ends; cones that were shown stay shown though the spotted hero has left stealth.
    /// </summary>
    private void ShowSpotting(BattleEngine engine, IBattleEvent battleEvent)
    {
        if (battleEvent is CombatStarted started)
        {
            ShowVision(engine, started.Spotter);
        }
    }

    private void ShowVision(BattleEngine engine, UnitId? spotter)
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
        foreach (var view in Board.Units.All)
        {
            var unit = state.GetUnit(view.Id);
            view.Visual.SetCrouched(unit.IsSneaking && unit.IsAlive && !state.IsCombatant(unit.Id)); // Rulebook §18
        }

        var sneaking = state.Mode == BattleMode.Exploration && state.Units.Any(u =>
            u.IsAlive && u.IsSneaking && !state.IsCombatant(u.Id));
        var conesShown = sneaking || (spotter is not null && _conesShown); // a spotting keeps the cones it had
        _conesShown = conesShown;
        Board.Vision.SetCones(!conesShown ? [] : state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Enemy
                && (!state.IsCombatant(u.Id) || u.Id == spotter)
                && !u.IsHidden) // an ambusher's cone stays unseen (Rulebook §18)
            .SelectMany(u => engine.GetVisionCells(u.Id)));
        Board.Exits.SetCells(_encounter is null || !Campaign.Active ? [] : OpenExits(engine, _encounter)
            .SelectMany(e => e.Cells)
            .Select(c => new GridPos(c.X, c.Y)));
    }

    /// <summary>
    /// The world clock during combats (Rulebook §18): every <see cref="BattleSettings.WorldTickSeconds"/>,
    /// while a combat runs (no reaction waiting), the tick from <paramref name="nextTick"/> walks the heroes outside it
    /// and moves the patrols; it is played on <paramref name="world"/> beside the combat (a hero joining shows its
    /// initiative dice there). Exploring ticks come from the main loop instead. Ends with the battle; a failing tick is
    /// logged and the clock goes on.
    /// </summary>
    private async Task RunWorldClockAsync(BattleEngine engine, EventPlayer world, Func<ICommand?> nextTick)
    {
        while (!_left && engine.State.Phase != BattlePhase.Ended)
        {
            try
            {
                await world.PauseAsync(Settings.WorldTickSeconds);
                if (_left || engine.State.Phase != BattlePhase.InProgress || engine.PendingReactions is not null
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

    /// <summary>
    /// A portrait click (party panel or turn order): the camera glides to that unit — unless it already follows it (the
    /// exploration controller made it the leader, or gave it the board).
    /// </summary>
    private void CenterOn(UnitId unit)
    {
        if (Board.Camera is BoardCamera camera && Board.Units.Find(unit) is { } view && camera.Following != view)
        {
            camera.CenterOn(view);
        }
    }

    private static IReadOnlyList<IBattleEvent> Execute(BattleEngine engine, ICommand command)
    {
        var result = engine.Execute(command);
        return result.IsAccepted
            ? result.Events
            : throw new InvalidOperationException($"Validated command {command} was rejected: {result.Reason}.");
    }
}
