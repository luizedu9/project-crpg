using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using Crpg.Game.Input;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Units;
using Crpg.Game.UI;
using Godot;

namespace Crpg.Game.Battle;

/// <summary>
/// Routes player intents during a player unit's turn (spec §4): manages Move/Targeting modes, shows highlights and
/// previews from Core queries, and turns clicks into commands. Only commands Core validates are returned.
/// </summary>
public sealed class PlayerTurnController
{
    private readonly BattleEngine _engine;
    private readonly BattleInput _input;
    private readonly HighlightLayer _highlights;
    private readonly ActionBar _actionBar;
    private readonly TargetTooltip _tooltip;
    private readonly InventoryPanel _inventory;
    private readonly WeaponSprites _weaponSprites;
    private TaskCompletionSource<ICommand>? _pending;
    private UnitId _unit;
    private int? _abilityIndex;
    private ReachableArea? _reachable;

    /// <summary>Subscribes to input and action bar intents; they are ignored while no command is requested.</summary>
    public PlayerTurnController(
        BattleEngine engine, BattleInput input, HighlightLayer highlights, Hud hud, WeaponSprites weaponSprites)
    {
        _engine = engine;
        _input = input;
        _highlights = highlights;
        _actionBar = hud.ActionBar;
        _tooltip = hud.Tooltip;
        _inventory = hud.Inventory;
        _weaponSprites = weaponSprites;
        input.InventoryToggled += ToggleInventory;
        _inventory.CloseRequested += _inventory.Close;
        _inventory.WeaponSelected += id => Complete(new EquipWeaponCommand(_unit, id));
        input.CellHovered += _ => UpdateHover();
        input.CellClicked += cell => OnCellClicked(BattleInput.ToGridPos(cell));
        input.CancelRequested += OnCancel;
        input.EndTurnRequested += () => Complete(new EndTurnCommand(_unit));
        _actionBar.AbilitySelected += OnAbilitySelected;
        _actionBar.EndTurnPressed += () => Complete(new EndTurnCommand(_unit));
    }

    /// <summary>Current mode (Idle when no command is being requested).</summary>
    public InputMode Mode { get; private set; } = InputMode.Idle;

    /// <summary>Enables input for <paramref name="unit"/> and completes with the first valid command the player issues.</summary>
    public Task<ICommand> RequestCommandAsync(UnitId unit)
    {
        _unit = unit;
        _pending = new TaskCompletionSource<ICommand>(TaskCreationOptions.RunContinuationsAsynchronously);
        _actionBar.ShowTurn(TooltipText.ForResources(Self), BuildActionGroups());
        EnterDefaultMode();
        return _pending.Task;
    }

    private Unit Self => _engine.State.GetUnit(_unit);

    /// <summary>Weapon | Kinetic | Thermal groups (MAGIC_SPEC §9); a disabled button's tooltip says why.</summary>
    private List<ActionGroup> BuildActionGroups()
    {
        var self = Self;
        var buttons = self.Abilities.Select((ability, index) => (ability, button: ToButton(self, ability, index))).ToList();
        List<ActionButton> Group(Func<AbilityDefinition, bool> filter) =>
            buttons.Where(b => filter(b.ability)).Select(b => b.button).ToList();
        return
        [
            new ActionGroup("Weapon", Group(a => !a.IsSpell)),
            new ActionGroup("Kinetic", Group(a => a.Spell?.School == SpellSchool.Kinetic)),
            new ActionGroup("Thermal", Group(a => a.Spell?.School == SpellSchool.Thermal)),
        ];
    }

    private ActionButton ToButton(Unit self, AbilityDefinition ability, int index)
    {
        var description = TooltipText.ForAbility(ability);
        if (self.Resources.Actions < 1)
        {
            var reason = TooltipText.ForReason(ValidationReason.NoActionLeft);
            return new ActionButton(index, ability.Name, "", false, $"{reason}\n{description}");
        }

        if (_engine.PreviewCost(_unit, ability.Id) is not { } cost)
        {
            var range = ability.MinRange == ability.MaxRange
                ? $"{ability.MaxRange}"
                : $"{ability.MinRange}–{ability.MaxRange}";
            var dice = ability.Damage;
            var damage = new Crpg.Core.Dice.DiceExpression(dice.Count, dice.Sides, dice.Bonus + self.DamageBonus);
            return new ActionButton(index, ability.Name, $"{damage} · range {range}", true, description);
        }

        var costText = TooltipText.ForCost(cost);
        return cost.IsAffordable
            ? new ActionButton(index, ability.Name, costText, true, description)
            : new ActionButton(index, ability.Name, costText, false, $"{costText}\n{description}");
    }

    private bool IsActive => _pending is not null;

    private AbilityDefinition? SelectedAbility => _abilityIndex is { } i ? Self.Abilities[i] : null;

    private void EnterDefaultMode()
    {
        _abilityIndex = null;
        _actionBar.SetSelected(null);
        Mode = Self.Resources.MovePoints > 0 ? InputMode.Move : InputMode.Idle;
        _reachable = Mode == InputMode.Move ? _engine.GetReachable(_unit) : null;
        _highlights.ShowReachable(_reachable?.Cells.ToList() ?? []);
        UpdateHover();
    }

    private void OnAbilitySelected(int index)
    {
        if (!IsActive || index < 0 || index >= Self.Abilities.Count || Self.Resources.Actions < 1)
        {
            return;
        }

        if (_abilityIndex == index)
        {
            EnterDefaultMode();
            return;
        }

        _abilityIndex = index;
        _actionBar.SetSelected(index);
        Mode = InputMode.Targeting;
        _highlights.ShowTargeting(_engine.GetTargetingArea(_unit, Self.Abilities[index].Id));
        UpdateHover();
    }

    private void OnCancel()
    {
        if (!IsActive)
        {
            return;
        }

        if (_inventory.IsOpen)
        {
            _inventory.Close();
        }
        else if (Mode == InputMode.Targeting)
        {
            EnterDefaultMode();
        }
    }

    /// <summary>I key: the inventory opens only while the player is being asked for a command (spec §3.12).</summary>
    private void ToggleInventory()
    {
        if (!IsActive)
        {
            return;
        }

        if (_inventory.IsOpen)
        {
            _inventory.Close();
            return;
        }

        if (Mode == InputMode.Targeting)
        {
            EnterDefaultMode();
        }

        _inventory.ShowInventory(Self, _weaponSprites.For);
    }

    private void OnCellClicked(GridPos cell)
    {
        if (!IsActive)
        {
            return;
        }

        if (Mode == InputMode.Move && _reachable?.CanReach(cell) == true)
        {
            Complete(new MoveCommand(_unit, cell));
        }
        else if (Mode == InputMode.Targeting && SelectedAbility is { } ability)
        {
            Complete(new UseAbilityCommand(_unit, ability.Id, cell));
        }
    }

    private void UpdateHover()
    {
        var cell = _input.HoveredCell;
        _highlights.ShowHover(IsActive ? cell : null);
        _highlights.ShowPath([]);
        _tooltip.HideText();
        if (!IsActive || cell is not { } hovered)
        {
            return;
        }

        var unitThere = _engine.State.UnitAt(hovered);
        if (Mode == InputMode.Targeting && SelectedAbility is { } ability && unitThere is not null)
        {
            _tooltip.ShowText(TooltipText.ForAttack(unitThere, _engine.PreviewAbility(_unit, ability.Id, hovered)));
        }
        else if (Mode == InputMode.Move && _reachable?.TryGetPath(hovered) is { } path)
        {
            _highlights.ShowPath(path.Cells);
            _tooltip.ShowText(TooltipText.ForMove(path.Cost, Self.Resources.MovePoints));
        }
        else if (unitThere is not null)
        {
            _tooltip.ShowText(TooltipText.ForUnit(unitThere));
        }
    }

    private void Complete(ICommand command)
    {
        if (_pending is not { } pending || !_engine.Validate(command).IsValid)
        {
            return;
        }

        _pending = null;
        Mode = InputMode.Idle;
        _reachable = null;
        _actionBar.SetInteractive(false);
        _highlights.Clear();
        _tooltip.HideText();
        _inventory.Close();
        pending.SetResult(command);
    }
}
