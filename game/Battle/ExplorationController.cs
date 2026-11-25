using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Units;
using Crpg.Game.Input;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Units;
using Crpg.Game.UI;

namespace Crpg.Game.Battle;

/// <summary>
/// Routes player intents outside combat (EXPLORATION_SPEC §1.2): click a cell to lead the party there, Tab or a portrait
/// click to change the leader, I for the leader's inventory (equipping is free). The action bar stays hidden. Only
/// commands Core validates are returned.
/// </summary>
public sealed class ExplorationController
{
    private readonly BattleEngine _engine;
    private readonly BattleInput _input;
    private readonly HighlightLayer _highlights;
    private readonly Hud _hud;
    private readonly BoardView _board;
    private readonly ItemSprites _itemSprites;
    private TaskCompletionSource<ICommand>? _pending;
    private ReachableArea? _reachable;
    private bool _reopenInventory;
    private UnitId? _leader;

    /// <summary>Subscribes to input, inventory and portrait intents; they are ignored while no command is requested.</summary>
    public ExplorationController(
        BattleEngine engine, BattleInput input, BoardView board, Hud hud, ItemSprites itemSprites)
    {
        _engine = engine;
        _input = input;
        _board = board;
        _highlights = board.Highlights;
        _hud = hud;
        _itemSprites = itemSprites;
        input.CellHovered += _ => UpdateHover();
        input.CellClicked += cell => OnCellClicked(BattleInput.ToGridPos(cell));
        input.LeaderCycleRequested += CycleLeader;
        input.InventoryToggled += ToggleInventory;
        input.CancelRequested += () =>
        {
            if (IsActive)
            {
                _hud.Inventory.Close();
            }
        };
        hud.TurnOrderBar.PortraitClicked += SetLeader;
        hud.Inventory.ItemSelected += id => CompleteFromInventory(new EquipItemCommand(Leader, id));
        hud.Inventory.SlotSelected += slot => CompleteFromInventory(new UnequipItemCommand(Leader, (EquipmentSlot)slot));
    }

    /// <summary>The party member the others follow: the chosen one while it lives, else the first living party member.</summary>
    public UnitId Leader => _leader is { } id && _engine.State.GetUnit(id).IsAlive
        ? id
        : Party.FirstOrDefault();

    private IReadOnlyList<UnitId> Party => _engine.State.Units
        .Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player)
        .Select(u => u.Id)
        .ToList();

    private bool IsActive => _pending is not null;

    /// <summary>Enables exploring input and completes with the first valid command the player issues.</summary>
    public Task<ICommand> RequestCommandAsync()
    {
        _leader = Leader;
        _pending = new TaskCompletionSource<ICommand>(TaskCreationOptions.RunContinuationsAsynchronously);
        _hud.ActionBar.SetInteractive(false);
        Refresh(followLeader: true);
        if (_reopenInventory)
        {
            _hud.Inventory.ShowInventory(_engine.State.GetUnit(Leader), _itemSprites.For);
        }

        _reopenInventory = false;
        return _pending.Task;
    }

    private void Refresh(bool followLeader)
    {
        _reachable = _engine.GetExploreReachable(Leader);
        _hud.TurnOrderBar.ShowParty(Party, Leader);
        if (followLeader && _board.Camera is BoardCamera camera)
        {
            camera.Follow(_board.Units.Get(Leader));
        }

        UpdateHover();
    }

    private void SetLeader(UnitId id)
    {
        if (!IsActive || !Party.Contains(id))
        {
            return;
        }

        _leader = id;
        if (_hud.Inventory.IsOpen)
        {
            _hud.Inventory.ShowInventory(_engine.State.GetUnit(id), _itemSprites.For);
        }

        Refresh(followLeader: true);
    }

    private void CycleLeader()
    {
        var party = Party;
        if (IsActive && party.Count > 0)
        {
            SetLeader(party[(party.ToList().IndexOf(Leader) + 1) % party.Count]);
        }
    }

    private void ToggleInventory()
    {
        if (!IsActive)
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

    private void OnCellClicked(GridPos cell)
    {
        if (IsActive)
        {
            Complete(new ExploreMoveCommand(Leader, cell));
        }
    }

    /// <summary>
    /// Hover while exploring: a unit shows its summary; a reachable cell shows the path the party leader will walk;
    /// any other cell says why it can't be reached. Does nothing while no command is requested (combat hover belongs to
    /// <see cref="PlayerTurnController"/>).
    /// </summary>
    private void UpdateHover()
    {
        if (!IsActive)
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

        if (_engine.State.UnitAt(hovered) is { } unitThere)
        {
            _hud.Tooltip.ShowText(TooltipText.ForUnit(unitThere));
        }
        else if (_reachable?.TryGetPath(hovered) is { } path)
        {
            _highlights.ShowPath(path.Cells);
            _hud.Tooltip.ShowText($"Walk {path.Cost} {(path.Cost == 1 ? "cell" : "cells")}");
        }
        else
        {
            var reason = _engine.Validate(new ExploreMoveCommand(Leader, hovered)).Reason;
            _hud.Tooltip.ShowText(TooltipText.ForReason(reason));
        }
    }

    /// <summary>An equip / unequip from the inventory window: it reopens after the command is presented.</summary>
    private void CompleteFromInventory(ICommand command)
    {
        if (IsActive && _engine.Validate(command).IsValid)
        {
            _reopenInventory = true;
            Complete(command);
        }
    }

    private void Complete(ICommand command)
    {
        if (_pending is not { } pending || !_engine.Validate(command).IsValid)
        {
            return;
        }

        _pending = null;
        _reachable = null;
        _highlights.Clear();
        _hud.Tooltip.HideText();
        _hud.Inventory.Close();
        pending.SetResult(command);
    }
}
