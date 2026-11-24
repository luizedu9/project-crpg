using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;
using Crpg.Core.Items;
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
    private readonly ItemSprites _itemSprites;
    private readonly IReadOnlyDictionary<string, Texture2D?> _abilityIcons;
    private readonly ReactionToggles _toggles;
    private TaskCompletionSource<ICommand>? _pending;
    private bool _reopenInventory;
    private UnitId _unit;
    private int? _abilityIndex;
    private ReachableArea? _reachable;

    /// <summary>
    /// Subscribes to input and action bar intents; they are ignored while no command is requested.
    /// <paramref name="abilityIcons"/>: ability icons from <see cref="Crpg.Game.Data.EncounterContent.AbilityIcons"/>;
    /// <paramref name="toggles"/>: the reactions the player switched off (REACTIONS column).
    /// </summary>
    public PlayerTurnController(
        BattleEngine engine,
        BattleInput input,
        HighlightLayer highlights,
        Hud hud,
        ItemSprites itemSprites,
        IReadOnlyDictionary<string, Texture2D?> abilityIcons,
        ReactionToggles toggles)
    {
        _engine = engine;
        _input = input;
        _highlights = highlights;
        _actionBar = hud.ActionBar;
        _tooltip = hud.Tooltip;
        _inventory = hud.Inventory;
        _itemSprites = itemSprites;
        _abilityIcons = abilityIcons;
        _toggles = toggles;
        input.InventoryToggled += ToggleInventory;
        _actionBar.InventoryPressed += ToggleInventory;
        _inventory.CloseRequested += _inventory.Close;
        _inventory.ItemSelected += id => CompleteFromInventory(new EquipItemCommand(_unit, id));
        _inventory.ItemUsed += id => CompleteFromInventory(new UseItemCommand(_unit, id));
        _inventory.SlotSelected += slot => CompleteFromInventory(new UnequipItemCommand(_unit, (EquipmentSlot)slot));
        input.CellHovered += _ => UpdateHover();
        input.CellClicked += cell => OnCellClicked(BattleInput.ToGridPos(cell));
        input.CancelRequested += OnCancel;
        input.EndTurnRequested += () => Complete(new EndTurnCommand(_unit));
        _actionBar.AbilitySelected += OnAbilitySelected;
        _actionBar.EndTurnPressed += () => Complete(new EndTurnCommand(_unit));
        _actionBar.ReactionToggled += OnReactionToggled;
    }

    /// <summary>Current mode (Idle when no command is being requested).</summary>
    public InputMode Mode { get; private set; } = InputMode.Idle;

    /// <summary>Enables input for <paramref name="unit"/> and completes with the first valid command the player issues.</summary>
    public Task<ICommand> RequestCommandAsync(UnitId unit)
    {
        var reopen = _reopenInventory && unit == _unit;
        _reopenInventory = false;
        _unit = unit;
        _pending = new TaskCompletionSource<ICommand>(TaskCreationOptions.RunContinuationsAsynchronously);
        _actionBar.ShowTurn(BuildStatus(), BuildActionGroups(), BuildReactions());
        EnterDefaultMode();
        if (reopen)
        {
            _inventory.ShowInventory(Self, _itemSprites.For);
        }

        return _pending.Task;
    }

    private Unit Self => _engine.State.GetUnit(_unit);

    /// <summary>Status icons: the right-hand weapon, then action, bonus action, reaction, move, mana, kinetic and thermal.</summary>
    private TurnStatus BuildStatus()
    {
        var self = Self;
        return new TurnStatus(
            _itemSprites.For(self.EquippedWeapon?.Id),
            $"{self.Definition.Name}: {TooltipText.ForWeapon(self)}",
            self.Resources.Actions,
            self.Resources.BonusActions,
            self.HasReaction,
            self.Resources.MovePoints,
            self.Definition.Speed,
            self.Mana,
            self.Kinetic,
            self.Thermal);
    }

    /// <summary>
    /// The REACTIONS column (MAGIC_SPEC §9): the opportunity attack (when the unit has a melee attack), then its reaction
    /// spells, each with its toggle state and whether it could be taken now.
    /// </summary>
    private List<ReactionIcon> BuildReactions()
    {
        var self = Self;
        var ready = self.CanReact ? "Reaction ready" : "Reaction spent (back at the start of your next turn)";
        var icons = new List<ReactionIcon>();
        if (_engine.GetOpportunityAttack(_unit) is { } attack)
        {
            const string key = ReactionToggles.OpportunityAttackKey;
            icons.Add(new ReactionIcon(
                key,
                "Opportunity attack",
                null,
                !_toggles.IsOff(_unit, key),
                self.CanReact,
                $"{ready}\nStrike an enemy that walks out of your melee reach ({attack.Name}).",
                IsOpportunityAttack: true));
        }

        foreach (var spell in self.Definition.KnownSpells.Where(a => a.IsReaction))
        {
            var cost = spell.Spell!.Cost.Plan(self);
            icons.Add(new ReactionIcon(
                spell.Id.Value,
                spell.Name,
                _abilityIcons.GetValueOrDefault(spell.Id.Value),
                !_toggles.IsOff(_unit, spell.Id.Value),
                self.CanReact && cost.IsAffordable,
                $"{(cost.IsAffordable ? ready : TooltipText.ForCost(cost))} · offered {TooltipText.ForTrigger(spell.Spell)}"
                    + $"\n{TooltipText.ForAbility(spell)}"));
        }

        return icons;
    }

    /// <summary>A REACTIONS toggle was clicked: switch it and redraw the bar (only while a command is requested).</summary>
    private void OnReactionToggled(string key)
    {
        if (!IsActive)
        {
            return;
        }

        _toggles.Toggle(_unit, key);
        _actionBar.ShowTurn(BuildStatus(), BuildActionGroups(), BuildReactions());
        _actionBar.SetSelected(_abilityIndex);
    }

    /// <summary>Weapon | Kinetic | Thermal groups (MAGIC_SPEC §9); a disabled button's tooltip says why.</summary>
    private List<ActionGroup> BuildActionGroups()
    {
        var self = Self;
        var buttons = self.Abilities
            .Select((ability, index) => (ability, button: ToButton(self, ability, index) with { Icon = IconFor(self, ability) }))
            .ToList();
        List<ActionButton> Group(Func<AbilityDefinition, bool> filter) =>
            buttons.Where(b => filter(b.ability)).Select(b => b.button).ToList();
        return
        [
            new ActionGroup("Weapon", Group(a => !a.IsSpell)),
            new ActionGroup("Kinetic", Group(a => a.Spell?.School == SpellSchool.Kinetic && !a.IsReaction)),
            new ActionGroup("Thermal", Group(a => a.Spell?.School == SpellSchool.Thermal && !a.IsReaction)),
        ];
    }

    /// <summary>The ability's own icon (weapon abilities by weapon + ability id); a weapon ability without one shows the weapon.</summary>
    private Texture2D? IconFor(Unit self, AbilityDefinition ability)
    {
        if (ability.Source != AbilitySource.Weapon)
        {
            return _abilityIcons.GetValueOrDefault(ability.Id.Value);
        }

        var weaponId = self.EquippedWeapon?.Id;
        return weaponId is null
            ? null
            : _abilityIcons.GetValueOrDefault(Crpg.Game.Data.ContentMapper.WeaponAbilityKey(weaponId, ability.Id.Value))
              ?? _itemSprites.For(weaponId);
    }

    private ActionButton ToButton(Unit self, AbilityDefinition ability, int index)
    {
        var description = TooltipText.ForAbility(ability);
        if (SpentReason(self, ability) is { } spent)
        {
            var reason = TooltipText.ForReason(spent);
            return new ActionButton(index, ability.Name, "", false, $"{reason}\n{description}");
        }

        if (_engine.PreviewCost(_unit, ability.Id) is not { } cost)
        {
            var range = ability.MinRange == ability.MaxRange
                ? $"{ability.MaxRange}"
                : $"{ability.MinRange}–{ability.MaxRange}";
            var dice = ability.Damage;
            var damage = new Crpg.Core.Dice.DiceExpression(dice.Count, dice.Sides, dice.Bonus + self.DamageBonus);
            var detail = $"{damage} · range {range}";
            if (ability.Ammunition is not { } ammo)
            {
                return new ActionButton(index, ability.Name, detail, true, description);
            }

            var loaded = TooltipText.ForAmmunition(self);
            var onHit = self.EquippedAmmunition?.Item is AmmunitionDefinition { OnHit.Count: > 0 } a
                ? $"\n{TooltipText.ForItem(a)}"
                : "";
            return self.Inventory.HasAmmunition(ammo)
                ? new ActionButton(index, ability.Name, $"{detail} · {loaded}", true, $"{description}{onHit}")
                : new ActionButton(index, ability.Name, $"{detail} · {loaded}", false,
                    $"{TooltipText.ForReason(ValidationReason.NoAmmunition)}\n{description}");
        }

        var costText = TooltipText.ForCost(cost);
        if (ability.Spell?.ThermalAtLeast is { } warmest && self.Thermal.Value < warmest)
        {
            var reason = $"{TooltipText.ForReason(ValidationReason.TooCold)} (needs thermal ≥ +{warmest})";
            return new ActionButton(index, ability.Name, costText, false, $"{reason}\n{description}");
        }

        if (ability.Spell?.Effects.Any(e => e is ThermalTransferEffect) == true && self.Thermal.Value == 0)
        {
            var reason = TooltipText.ForReason(ValidationReason.NoThermalToMove);
            return new ActionButton(index, ability.Name, costText, false, $"{reason}\n{description}");
        }

        if (ability.Spell?.ThermalAtMost is { } coldest && self.Thermal.Value > coldest)
        {
            var reason = $"{TooltipText.ForReason(ValidationReason.TooWarm)} (needs thermal ≤ {coldest})";
            return new ActionButton(index, ability.Name, costText, false, $"{reason}\n{description}");
        }

        if (ability.Ammunition is { } shot)
        {
            var loaded = self.Inventory.AmmunitionFor(shot);
            var detail = $"{costText} · {TooltipText.ForAmmunition(self)}";
            return loaded is null
                ? new ActionButton(index, ability.Name, detail, false,
                    $"{TooltipText.ForReason(ValidationReason.NoAmmunition)}\n{description}")
                : new ActionButton(index, ability.Name, detail, cost.IsAffordable,
                    cost.IsAffordable
                        ? $"{description}\n{TooltipText.ForItem(loaded)}"
                        : $"{costText}\n{description}");
        }

        return cost.IsAffordable
            ? new ActionButton(index, ability.Name, costText, true, description)
            : new ActionButton(index, ability.Name, costText, false, $"{costText}\n{description}");
    }

    /// <summary>Why the turn resource the ability costs (Action or bonus action) is gone; null when it is available.</summary>
    private static ValidationReason? SpentReason(Unit self, AbilityDefinition ability) => ability.Cost switch
    {
        AbilityCost.BonusAction when self.Resources.BonusActions < 1 => ValidationReason.NoBonusActionLeft,
        AbilityCost.Action when self.Resources.Actions < 1 => ValidationReason.NoActionLeft,
        _ => null,
    };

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
        if (!IsActive || index < 0 || index >= Self.Abilities.Count || SpentReason(Self, Self.Abilities[index]) is not null)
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

    /// <summary>I key or the bag button: the inventory opens only while the player is being asked for a command (spec §3.12).</summary>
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

        _inventory.ShowInventory(Self, _itemSprites.For);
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
        _highlights.ShowArea([]);
        _tooltip.HideText();
        if (!IsActive || cell is not { } hovered)
        {
            return;
        }

        var unitThere = _engine.State.UnitAt(hovered);
        if (Mode == InputMode.Targeting && SelectedAbility is { Spell.Area: not null } area)
        {
            var cells = _engine.GetAreaCells(_unit, area.Id, hovered);
            _highlights.ShowArea(cells);
            var valid = _engine.Validate(new UseAbilityCommand(_unit, area.Id, hovered));
            var units = cells.Select(_engine.State.UnitAt).OfType<Unit>().Distinct().ToList();
            _tooltip.ShowText(valid.IsValid
                ? TooltipText.ForArea(Self, area, units)
                : TooltipText.ForReason(valid.Reason));
        }
        else if (Mode == InputMode.Targeting && SelectedAbility is { } ability && unitThere is not null)
        {
            var onHit = ability.Ammunition is null
                ? ""
                : TooltipText.ForOnHit(Self.EquippedAmmunition?.Item as AmmunitionDefinition, unitThere);
            _tooltip.ShowText(TooltipText.ForAttack(unitThere, _engine.PreviewAbility(_unit, ability.Id, hovered), onHit));
        }
        else if (Mode == InputMode.Move && _reachable?.TryGetPath(hovered) is { } path)
        {
            var threats = _engine.PreviewMove(_unit, hovered);
            _highlights.ShowPath(path.Cells, threats.Select(t => t.From).ToList());
            var move = TooltipText.ForMove(path.Cost, Self.Resources.MovePoints);
            _tooltip.ShowText(threats.Count == 0
                ? move
                : $"{move}\n{TooltipText.ForOpportunityAttacks(threats.Select(t => _engine.State.GetUnit(t.Reactor)))}");
        }
        else if (unitThere is not null)
        {
            _tooltip.ShowText(TooltipText.ForUnit(unitThere));
        }
    }

    /// <summary>An equip / unequip / item use from the inventory window: it reopens on the next request of the same unit.</summary>
    private void CompleteFromInventory(ICommand command)
    {
        if (_pending is not null && _engine.Validate(command).IsValid)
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
        Mode = InputMode.Idle;
        _reachable = null;
        _actionBar.SetInteractive(false);
        _highlights.Clear();
        _tooltip.HideText();
        _inventory.Close();
        pending.SetResult(command);
    }
}
