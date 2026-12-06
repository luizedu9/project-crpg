using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Exploration;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Units;
using Crpg.Game.Input;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Units;
using Crpg.Game.UI;
using Godot;

namespace Crpg.Game.Battle;

/// <summary>
/// Routes player intents for heroes outside combat while the world runs on a real-time clock (PROJECT_SPEC §4.7,
/// Rulebook §18). Exploring, linked (the chain button): a click sets where the party leader walks (one step per world
/// tick, changeable any time) and the others follow in the formation (the formation button); unlinked: a click walks
/// only the selected hero, the others keep walking to where they were sent or stand. Tab or a portrait click selects
/// the leader, I opens its inventory (equipping is free), C toggles stealth (the whole party when linked). During a
/// combat, heroes left out of it are listed in the turn-order bar's Exploring strip: clicking one takes the board for it
/// (clicks walk it alone in real time, Esc or a fighter's portrait gives the board back to the combat). The action bar
/// stays hidden while exploring. Only commands Core validates are returned.
/// </summary>
public sealed class ExplorationController
{
    private readonly BattleEngine _engine;
    private readonly BattleInput _input;
    private readonly HighlightLayer _highlights;
    private readonly Hud _hud;
    private readonly BoardView _board;
    private readonly ItemSprites _itemSprites;
    private readonly Func<double, Task> _pause;
    private readonly double _tickSeconds;
    private TaskCompletionSource? _wake;
    private readonly Queue<ICommand> _queued = new();
    private ReachableArea? _reachable;
    private bool _exploring;
    private bool _reopenInventory;
    private bool _reopenLoot;
    private bool _refreshTrading;
    private UnitId? _talkTo;
    private GridPos? _readSign;
    private UnitId? _leader;
    private UnitId? _outside;
    private GridPos? _destination;
    private readonly Dictionary<UnitId, GridPos> _solo = [];
    private readonly HashSet<UnitId> _rested = [];
    private bool _arrived;
    private ulong _lastTick;
    private bool _restStep;

    /// <summary>
    /// Subscribes to input, inventory and portrait intents (ignored when no hero outside combat is controlled).
    /// <paramref name="pause"/> waits game time; <paramref name="tickSeconds"/> is the world clock's period.
    /// </summary>
    public ExplorationController(
        BattleEngine engine,
        BattleInput input,
        BoardView board,
        Hud hud,
        ItemSprites itemSprites,
        Func<double, Task> pause,
        double tickSeconds)
    {
        _engine = engine;
        _input = input;
        _board = board;
        _highlights = board.Highlights;
        _hud = hud;
        _itemSprites = itemSprites;
        _pause = pause;
        _tickSeconds = tickSeconds;
        input.CellHovered += _ => UpdateHover();
        input.CellClicked += cell => OnCellClicked(BattleInput.ToGridPos(cell));
        input.LeaderCycleRequested += CycleLeader;
        input.InventoryToggled += ToggleInventory;
        input.CancelRequested += OnCancel;
        hud.Party.PortraitClicked += OnPortraitClicked;
        hud.Inventory.ItemSelected += EquipFromInventory;
        hud.Inventory.SlotSelected += slot => QueueFromInventory(new UnequipItemCommand(Leader, (EquipmentSlot)slot));
        hud.Inventory.ItemUsed += id => QueueFromInventory(new UseItemCommand(Leader, id)); // free (Rulebook §8.1)
        input.LootToggled += ToggleLoot;
        hud.Loot.CollectRequested += (drop, hero) => QueueFromLoot([new CollectDropCommand(hero, drop)]);
        hud.Loot.CollectAllRequested += (drops, hero) =>
            QueueFromLoot(drops.Select(d => (ICommand)new CollectDropCommand(hero, d)).ToList());
        input.TradeToggled += ToggleTrade;
        input.StealthToggled += ToggleStealth;
        hud.Party.ChainToggled += ToggleChain;
        hud.Party.FormationToggled += ToggleFormation;
        hud.Shop.BuyRequested += (buyer, vendor, item) => QueueTrading(new BuyItemCommand(buyer, vendor, item));
        hud.Trade.GiveItemRequested += (from, to, item, quantity) =>
            QueueTrading(new GiveItemCommand(from, to, item, quantity));
        hud.Trade.GiveGoldRequested += (from, to, amount) => QueueTrading(new GiveGoldCommand(from, to, amount));
    }

    /// <summary>The map's signs by cell (Rulebook §18): title and text; clicking one walks the leader over to read it.</summary>
    public IReadOnlyDictionary<GridPos, (string Title, string Text)> Signs { get; set; } =
        new Dictionary<GridPos, (string Title, string Text)>();

    /// <summary>The label of the open exit on a cell (a campaign map, Rulebook §18), else null; hover shows it.</summary>
    public Func<GridPos, string?> ExitLabel { get; set; } = _ => null;

    /// <summary>
    /// True while the party walks together (the chain button, Rulebook §18): one click walks the leader and the others
    /// follow in <see cref="Formation"/>. False: each hero walks alone. Starts linked; travelling between maps links it.
    /// </summary>
    public bool Linked { get; private set; } = true;

    /// <summary>How a linked party walks: single file or two abreast (the formation button, Rulebook §18).</summary>
    public PartyFormation Formation { get; private set; } = PartyFormation.Line;

    /// <summary>Raised when a hero outside combat gives the board back to the combat (the turn controller redraws).</summary>
    public event Action? BoardReleased;

    /// <summary>
    /// True while this controller owns board clicks and hover: exploring, or a hero outside a running combat is
    /// selected. The combat turn controller ignores the board meanwhile.
    /// </summary>
    public bool OwnsBoard => _exploring || OutsideSelected is not null;

    /// <summary>
    /// The hero that leads: exploring, the chosen party member while it lives (else the first living one); during a
    /// combat — also in the moment it starts, before <see cref="Deactivate"/> — the selected hero outside it (else the
    /// first hero outside it, else any living hero).
    /// </summary>
    public UnitId Leader => _exploring && _leader is { } id && _engine.State.GetUnit(id) is { IsAlive: true } chosen
        && !_engine.State.IsCombatant(chosen.Id)
            ? id
            : OutsideSelected ?? Party.FirstOrDefault(Heroes.FirstOrDefault());

    /// <summary>
    /// Where the controlled hero is walking, or null when it stands: linked and exploring, the party's destination;
    /// otherwise (unlinked, or a hero outside a combat) that hero's own walk.
    /// </summary>
    private GridPos? Goal
    {
        get => WalksAlone ? (_solo.TryGetValue(Leader, out var goal) ? goal : null) : _destination;
        set
        {
            if (!WalksAlone)
            {
                _destination = value;
            }
            else if (value is { } goal)
            {
                _solo[Leader] = goal;
            }
            else
            {
                _solo.Remove(Leader);
            }
        }
    }

    /// <summary>Whether heroes walk alone now: unlinked, or during a combat (the heroes outside it).</summary>
    private bool WalksAlone => !_exploring || !Linked;

    /// <summary>The hero outside the running combat whose walk the player controls now; null = the board is the combat's.</summary>
    private UnitId? OutsideSelected => _outside is { } id && _engine.State.Phase == BattlePhase.InProgress
        && _engine.State.GetUnit(id) is { IsAlive: true } hero && !_engine.State.IsCombatant(hero.Id)
            ? id
            : null;

    /// <summary>Living heroes outside combat (all of them while exploring), in placement order.</summary>
    private IReadOnlyList<UnitId> Party => _engine.State.Units
        .Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player && !_engine.State.IsCombatant(u.Id))
        .Select(u => u.Id)
        .ToList();

    private IReadOnlyList<UnitId> Heroes => _engine.State.Units
        .Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player)
        .Select(u => u.Id)
        .ToList();

    /// <summary>
    /// The next command while exploring: an equip / unequip from the inventory as soon as it is picked, otherwise — once a
    /// world tick has passed since the last one — a <see cref="WorldTickCommand"/> that walks the party one step toward
    /// <see cref="Destination"/> (dropped when reached or no longer reachable).
    /// </summary>
    public async Task<ICommand> RequestCommandAsync()
    {
        if (!_exploring)
        {
            _exploring = true;
            _outside = null;
            _destination = null;
            if (Linked)
            {
                _solo.Clear(); // linked again after the fight: the others close up behind the leader
            }

            _hud.ActionBar.SetInteractive(false);
            Refresh(followLeader: !_arrived); // the camera centers on the leader on arriving only, not after each fight
            _arrived = true;
            if (_engine.State.Drops.Count > 0)
            {
                ShowLoot(); // after a fight: the drops (Rulebook §8.6)
            }
        }
        else
        {
            Refresh(followLeader: false);
        }

        if (_reopenInventory)
        {
            _reopenInventory = false;
            _hud.Inventory.ShowInventory(_engine.State.GetUnit(Leader), _itemSprites.For);
        }

        if (_reopenLoot && _queued.Count == 0)
        {
            _reopenLoot = false;
            ShowLoot();
        }

        if (_refreshTrading && _queued.Count == 0)
        {
            _refreshTrading = false; // a purchase or hand-over was presented: stock, bags and gold changed
            _hud.Shop.Refresh();
            _hud.Trade.Refresh();
        }

        TalkIfArrived();

        var elapsed = (Time.GetTicksMsec() - _lastTick) / 1000.0;
        if (_queued.Count == 0 && elapsed < _tickSeconds)
        {
            _wake = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await Task.WhenAny(_pause(_tickSeconds - elapsed), _wake.Task);
            _wake = null;
        }

        while (_queued.TryDequeue(out var queued))
        {
            if (_engine.Validate(queued).IsValid)
            {
                return queued;
            }
        }

        _lastTick = Time.GetTicksMsec();
        return NextTick();
    }

    /// <summary>
    /// The world clock's command during a combat (Rulebook §18): a queued stealth toggle first; otherwise a tick in
    /// which each hero outside it that was sent somewhere walks alone toward it (the others stand) and the patrols move.
    /// Also refreshes the Exploring strip.
    /// </summary>
    public ICommand CombatTick()
    {
        if (_outside is not null && OutsideSelected is null)
        {
            Deselect(); // it joined the fight or fell
        }

        _hud.Party.SetSelected(OutsideSelected);
        while (_queued.TryDequeue(out var queued))
        {
            if (_engine.Validate(queued).IsValid)
            {
                return queued;
            }
        }

        var tick = NextTick();
        if (OutsideSelected is not null)
        {
            _reachable = _engine.GetExploreReachable(Leader);
            UpdateHover();
        }

        return tick;
    }

    /// <summary>Leaves exploration (a combat started): the board goes to the combat unless a hero outside it is selected.</summary>
    public void Deactivate()
    {
        if (!_exploring)
        {
            return;
        }

        _exploring = false;
        _destination = null;
        _queued.Clear();
        _hud.Party.SetPartyControls(enabled: false, Linked, Formation);
        _reopenLoot = false;
        _refreshTrading = false;
        _talkTo = null;
        _readSign = null;
        _highlights.Clear();
        _hud.Tooltip.HideText();
        _hud.Inventory.Close();
        _hud.Loot.Close();
        _hud.Shop.Close();
        _hud.Trade.Close();
        _hud.Notice.Close();
        _hud.Party.SetSelected(null);
    }

    /// <summary>
    /// The next world tick. Linked and exploring: the party walks behind the leader in <see cref="Formation"/>; while any
    /// of it sneaks, a step every other tick (Rulebook §18). Otherwise each hero sent somewhere walks alone (a sneaking
    /// one every other tick); arrived or blocked walks are dropped.
    /// </summary>
    private WorldTickCommand NextTick()
    {
        var leader = Leader; // never empty while a hero lives (a fight that just started leaves no one outside)
        if (!WalksAlone)
        {
            if (_destination == _engine.State.GetUnit(leader).Position
                || (_destination is { } goal && !_engine.Validate(new WorldTickCommand(leader, goal)).IsValid))
            {
                _destination = null; // arrived, or the way is gone (a patrol stepped in)
            }

            var sneaking = Party.Any(id => _engine.State.GetUnit(id).IsSneaking);
            _restStep = sneaking && _destination is not null && !_restStep; // stealth: half speed (Rulebook §18)
            // a sneaking rest tick stays in line: two abreast forms only once the walk has ended (Rulebook §18)
            return _restStep
                ? new WorldTickCommand(leader, null, PartyFormation.Line)
                : new WorldTickCommand(leader, _destination, Formation);
        }

        var walks = new List<SoloWalk>();
        var party = Party;
        foreach (var (id, goal) in _solo.ToList())
        {
            var walk = new SoloWalk(id, goal);
            var hero = _engine.State.GetUnit(id);
            if (!party.Contains(id) || hero.Position == goal
                || !_engine.Validate(new WorldTickCommand(id, Solo: [walk])).IsValid)
            {
                _solo.Remove(id); // arrived, joined the fight, fell, or the way is gone
                _rested.Remove(id);
            }
            else if (hero.IsSneaking && _rested.Add(id))
            {
                // stealth: this tick it rests, the next it steps (Rulebook §18)
            }
            else
            {
                _rested.Remove(id);
                walks.Add(walk);
            }
        }

        return new WorldTickCommand(leader, Solo: walks);
    }

    private void Refresh(bool followLeader)
    {
        _reachable = _engine.GetExploreReachable(Leader);
        _hud.Party.SetSelected(Leader);
        _hud.Party.SetPartyControls(enabled: true, Linked, Formation);
        if (followLeader)
        {
            Follow(Leader);
        }

        UpdateHover();
    }

    /// <summary>Glides the camera to <paramref name="unit"/> once (a portrait click, Tab, a new map); it doesn't keep following.</summary>
    private void Follow(UnitId unit)
    {
        if (_board.Camera is BoardCamera camera)
        {
            camera.CenterOn(_board.Units.Get(unit));
        }
    }

    /// <summary>
    /// A portrait click: exploring, that party member leads; in a combat, a hero outside it takes the board, a fighter
    /// gives it back.
    /// </summary>
    private void OnPortraitClicked(UnitId id)
    {
        if (_exploring)
        {
            SetLeader(id);
            return;
        }

        if (_engine.State.Phase != BattlePhase.InProgress)
        {
            return;
        }

        if (Party.Contains(id))
        {
            _outside = id;
            _highlights.Clear();
            _reachable = _engine.GetExploreReachable(id);
            _hud.Party.SetSelected(id);
            Follow(id);
            UpdateHover();
        }
        else if (_outside is not null)
        {
            Deselect();
        }
    }

    /// <summary>Gives the board back to the combat; heroes outside it already sent somewhere keep walking.</summary>
    private void Deselect()
    {
        _outside = null;
        _reachable = null;
        _highlights.Clear();
        _hud.Tooltip.HideText();
        _hud.Party.SetSelected(null);
        if (_board.Camera is BoardCamera camera)
        {
            camera.Follow(null);
        }

        BoardReleased?.Invoke();
    }

    private void SetLeader(UnitId id)
    {
        if (!_exploring || !Party.Contains(id))
        {
            return;
        }

        _leader = id;
        _destination = null; // linked: the new leader stands until sent; unlinked: each keeps its own walk
        if (_hud.Inventory.IsOpen)
        {
            _hud.Inventory.ShowInventory(_engine.State.GetUnit(id), _itemSprites.For);
        }

        Refresh(followLeader: true);
    }

    private void CycleLeader()
    {
        var party = Party.ToList();
        if (party.Count == 0)
        {
            return;
        }

        if (_exploring)
        {
            SetLeader(party[(party.IndexOf(Leader) + 1) % party.Count]);
        }
        else if (_engine.State.Phase == BattlePhase.InProgress)
        {
            OnPortraitClicked(party[(party.IndexOf(OutsideSelected ?? party[^1]) + 1) % party.Count]);
        }
    }

    private void ToggleInventory()
    {
        if (!_exploring)
        {
            return;
        }

        if (_hud.Inventory.IsOpen)
        {
            _hud.Inventory.Close();
        }
        else
        {
            _hud.Inventory.ShowInventory(_engine.State.GetUnit(Leader), _itemSprites.For);
        }
    }

    /// <summary>Esc / right click: closes the inventory, else stops the walk; a hero outside a combat standing gives the board back.</summary>
    private void OnCancel()
    {
        if (_exploring && _hud.Inventory.IsOpen)
        {
            _hud.Inventory.Close();
        }
        else if (_exploring && _hud.Loot.IsOpen)
        {
            _hud.Loot.Close();
        }
        else if (_exploring && _hud.Shop.IsOpen)
        {
            _hud.Shop.Close();
        }
        else if (_exploring && _hud.Trade.IsOpen)
        {
            _hud.Trade.Close();
        }
        else if (_hud.Notice.IsOpen)
        {
            _hud.Notice.Close();
        }
        else if (OwnsBoard && Goal is not null)
        {
            Goal = null;
        }
        else if (OutsideSelected is not null)
        {
            Deselect();
        }
    }

    /// <summary>
    /// A click sets where the leader walks (from the next tick on); a cell it can't reach is ignored. Exploring, a click
    /// on a vendor walks the leader to the cell in front of it and opens the talk on arrival (Rulebook §8.7); a click on
    /// a sign walks it beside the sign and shows the text on arrival (Rulebook §18).
    /// </summary>
    private void OnCellClicked(GridPos cell)
    {
        if (_exploring && _engine.State.UnitAt(cell) is { IsUnconscious: true, Faction: Faction.Player } fallen)
        {
            OpenRouse(fallen);
            return;
        }

        if (_exploring && _engine.State.UnitAt(cell) is { IsVendor: true, IsAlive: true } vendor)
        {
            _readSign = null;
            _talkTo = vendor.Id;
            if (!WalkBeside(vendor.Position, vendor.Position.Offset(vendor.Facing.Step().Dx, vendor.Facing.Step().Dy)))
            {
                _talkTo = null; // no way to reach it
            }

            return;
        }

        if (_exploring && Signs.ContainsKey(cell))
        {
            _talkTo = null;
            _readSign = cell;
            if (!WalkBeside(cell, null))
            {
                _readSign = null;
            }

            return;
        }

        if (OwnsBoard && cell != _engine.State.GetUnit(Leader).Position
            && _engine.Validate(new WorldTickCommand(Leader, cell)).IsValid)
        {
            Goal = cell;
            _talkTo = null;
            _readSign = null; // the camera stays where it is: only a portrait click centers it
        }
    }

    /// <summary>
    /// A click on an Unconscious hero while exploring (Rulebook §3.3): a menu with each standing hero's Rousing Draught,
    /// usable from anywhere on the map, like trading.
    /// </summary>
    private void OpenRouse(Unit fallen)
    {
        var options = new List<AidMenu.Option>();
        foreach (var hero in Heroes.Select(_engine.State.GetUnit))
        {
            foreach (var stack in hero.Inventory.Bag.Where(s => s.Item is ConsumableDefinition c
                && c.Effects.Any(e => e is RouseEffect)))
            {
                var command = new UseItemCommand(hero.Id, stack.Id, fallen.Id);
                var reason = _engine.Validate(command).Reason;
                options.Add(new AidMenu.Option(
                    $"{stack.Item.Name} — {hero.Definition.Name} ({stack.Quantity})",
                    reason == ValidationReason.None,
                    reason == ValidationReason.None ? TooltipText.ForItem(stack.Item, stack.Quantity) : TooltipText.ForReason(reason),
                    () => QueueTrading(command)));
            }
        }

        if (options.Count == 0)
        {
            options.Add(new AidMenu.Option("No Rousing Draught in the party", false, "Rousing Draughts are not sold.", () => { }));
        }

        _hud.Aid.Open($"{fallen.Definition.Name} · Unconscious", options);
    }

    /// <summary>
    /// Sends the leader to <paramref name="front"/> of <paramref name="target"/> when given and free, else to the cheapest
    /// free cell beside it; already beside it, what waits there happens at once. False when it can't be reached.
    /// </summary>
    private bool WalkBeside(GridPos target, GridPos? front)
    {
        var leader = _engine.State.GetUnit(Leader);
        if (Beside(leader.Position, target))
        {
            Goal = null;
            TalkIfArrived();
            return true;
        }

        var around = Enum.GetValues<Facing>()
            .Select(f => target.Offset(f.Step().Dx, f.Step().Dy))
            .Where(c => _reachable?.CanReach(c) == true && _engine.State.UnitAt(c) is null)
            .OrderBy(c => c != front)
            .ThenBy(c => _reachable!.CostTo(c))
            .Cast<GridPos?>()
            .FirstOrDefault();
        if (around is not { } goal || !_engine.Validate(new WorldTickCommand(Leader, goal)).IsValid)
        {
            return false;
        }

        Goal = goal;
        return true;
    }

    /// <summary>
    /// Once the leader stands beside the vendor or sign it walked to, opens the talk or shows the sign; drops it if the
    /// walk ended elsewhere.
    /// </summary>
    private void TalkIfArrived()
    {
        if (!_exploring)
        {
            return;
        }

        var at = _engine.State.GetUnit(Leader).Position;
        if (_readSign is { } sign)
        {
            if (Beside(at, sign))
            {
                _readSign = null;
                Goal = null;
                var (title, text) = Signs[sign];
                _hud.Notice.ShowText(title, text);
            }
            else if (Goal is null)
            {
                _readSign = null; // the walk stopped short
            }

            return;
        }

        if (_talkTo is not { } vendorId)
        {
            return;
        }

        var vendor = _engine.State.GetUnit(vendorId);
        if (Beside(at, vendor.Position))
        {
            _talkTo = null;
            Goal = null;
            _hud.Inventory.Close();
            _hud.Loot.Close();
            _hud.Trade.Close();
            _hud.Notice.Close();
            _hud.Shop.ShowGreeting(_engine.State, vendorId, Leader, _itemSprites.For);
        }
        else if (Goal is null)
        {
            _talkTo = null; // the walk stopped short (Esc, or the way closed)
        }
    }

    private static bool Beside(GridPos a, GridPos b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)) == 1;

    /// <summary>
    /// Hover while this controller owns the board: a unit shows its summary; a reachable cell shows the path the leader
    /// will walk; any other cell says why it can't be reached. Otherwise hover belongs to <see cref="PlayerTurnController"/>.
    /// </summary>
    private void UpdateHover()
    {
        if (!OwnsBoard)
        {
            return;
        }

        var cell = _input.HoveredCell;
        _highlights.ShowHover(cell);
        _highlights.ShowPath([]);
        if (cell is not { } hovered)
        {
            _hud.Tooltip.HideText();
            return;
        }

        if (_engine.State.UnitAt(hovered) is { IsHidden: true })
        {
            _hud.Tooltip.HideText(); // an ambusher lying hidden (Rulebook §18) gives nothing away
        }
        else if (_engine.State.UnitAt(hovered) is { } unitThere)
        {
            _hud.Tooltip.ShowText(TooltipText.ForUnit(unitThere));
        }
        else if (Signs.TryGetValue(hovered, out var sign))
        {
            _hud.Tooltip.ShowText(_exploring ? $"{sign.Title} — click to read" : sign.Title);
        }
        else if (_reachable?.TryGetPath(hovered) is { } path)
        {
            _highlights.ShowPath(path.Cells);
            var walk = $"Walk {path.Cost} {(path.Cost == 1 ? "cell" : "cells")}";
            _hud.Tooltip.ShowText(ExitLabel(hovered) is { } exit ? $"{exit}\n{walk}" : walk);
        }
        else
        {
            var reason = _engine.Validate(new WorldTickCommand(Leader, hovered)).Reason;
            _hud.Tooltip.ShowText(TooltipText.ForReason(reason));
        }
    }

    /// <summary>An equip / unequip from the inventory window: sent at once; the window reopens after it is presented.</summary>
    /// <summary>Equips a bag item on the leader; Alembic Bracers first ask which component they raise (Rulebook §8.9).</summary>
    private void EquipFromInventory(string id)
    {
        var leader = Leader;
        if (_exploring
            && AidMenu.ComponentOptions(
                _engine.State.GetUnit(leader), id,
                c => () => QueueFromInventory(new EquipItemCommand(leader, id, Component: c))) is { } options)
        {
            _hud.Aid.Open("Raise which component?", options);
            return;
        }

        QueueFromInventory(new EquipItemCommand(leader, id));
    }

    private void QueueFromInventory(ICommand command)
    {
        if (_exploring && _engine.Validate(command).IsValid)
        {
            _reopenInventory = true;
            _queued.Enqueue(command);
            _hud.Inventory.Close();
            _wake?.TrySetResult();
        }
    }

    /// <summary>Queues collecting drops (Rulebook §8.6); the window reopens afterwards while drops are left.</summary>
    private void QueueFromLoot(IReadOnlyList<ICommand> commands)
    {
        var valid = commands.Where(c => _exploring && _engine.Validate(c).IsValid).ToList();
        if (valid.Count == 0)
        {
            return;
        }

        foreach (var command in valid)
        {
            _queued.Enqueue(command);
        }

        _reopenLoot = true;
        _hud.Loot.Close();
        _wake?.TrySetResult();
    }

    /// <summary>
    /// C (Rulebook §18): the selected hero enters or leaves stealth — exploring and linked, the whole party follows its
    /// choice; during a combat, the hero outside it that holds the board. Sent as <see cref="SneakCommand"/>s.
    /// </summary>
    private void ToggleStealth()
    {
        UnitId? selected = _exploring ? Leader : OutsideSelected;
        if (selected is not { } id || !Party.Contains(id))
        {
            return;
        }

        var on = !_engine.State.GetUnit(id).IsSneaking;
        foreach (var hero in _exploring && Linked ? Party : [id])
        {
            _queued.Enqueue(new SneakCommand(hero, on));
        }

        _wake?.TrySetResult();
    }

    /// <summary>
    /// The chain button, exploring only (Rulebook §18): linked → unlinked (each hero walks alone, the party's walk
    /// stops); unlinked → linked behind the selected hero (every walk stops; the others walk back into formation).
    /// </summary>
    private void ToggleChain()
    {
        if (!_exploring)
        {
            return;
        }

        Linked = !Linked;
        _destination = null;
        _solo.Clear();
        _rested.Clear();
        _talkTo = null;
        _readSign = null;
        _hud.CombatLog.Append(Linked ? "The party walks together." : "Each hero walks alone.");
        Refresh(followLeader: false);
    }

    /// <summary>The formation button, exploring and linked only (Rulebook §18): line ↔ two abreast; the party re-forms.</summary>
    private void ToggleFormation()
    {
        if (!_exploring || !Linked)
        {
            return;
        }

        Formation = Formation == PartyFormation.Line ? PartyFormation.Box : PartyFormation.Line;
        Refresh(followLeader: false);
    }

    /// <summary>L while exploring: opens the loot window (when something lies on the ground) or closes it.</summary>
    private void ToggleLoot()
    {
        if (!_exploring)
        {
            return;
        }

        if (_hud.Loot.IsOpen)
        {
            _hud.Loot.Close();
        }
        else
        {
            ShowLoot();
        }
    }

    private void ShowLoot() => _hud.Loot.ShowDrops(_engine.State, Leader, _itemSprites.For);

    /// <summary>T while exploring: opens the trade window between heroes (Rulebook §8.1) or closes it.</summary>
    private void ToggleTrade()
    {
        if (!_exploring)
        {
            return;
        }

        if (_hud.Trade.IsOpen)
        {
            _hud.Trade.Close();
        }
        else
        {
            _hud.Shop.Close();
            _hud.Trade.ShowTrade(_engine.State, Leader, _itemSprites.For);
        }
    }

    /// <summary>
    /// A purchase (Rulebook §8.7) or a hand-over between heroes (§8.1): sent at once; the open shop and trade windows
    /// redraw after it is presented.
    /// </summary>
    /// <summary>
    /// Queues <paramref name="command"/> (a cheat from the F2 console, PROJECT_SPEC §4.12) for the next request while
    /// exploring, or for the next combat tick when a hero outside the combat holds the board; false when it is not
    /// valid now or neither is the case.
    /// </summary>
    public bool Submit(ICommand command)
    {
        if (!(_exploring || OwnsBoard) || !_engine.Validate(command).IsValid)
        {
            return false;
        }

        _queued.Enqueue(command);
        _wake?.TrySetResult();
        return true;
    }

    private void QueueTrading(ICommand command)
    {
        if (_exploring && _engine.Validate(command).IsValid)
        {
            _refreshTrading = true;
            _queued.Enqueue(command);
            _wake?.TrySetResult();
        }
    }
}
