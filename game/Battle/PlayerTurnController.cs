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
/// Routes player intents during a player unit's turn (PROJECT_SPEC §5): manages Move/Targeting modes, shows highlights and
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
    private GridPos? _firstTarget; // a two-target spell's first pick (Conduit Line, Rulebook §14; Shift Mass, §11)
    private GridPos? _pickCenter; // the target while the player picks cells (Flashpoint, Condense, Draw Water; Rulebook §12.3, §13)
    private readonly List<GridPos> _picked = [];
    private GridPos? _pickSecond; // Ground Slide's destination while the player picks its stone (Rulebook §16)
    private ReachableArea? _reachable;
    private readonly AidMenu _aid;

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
        _aid = hud.Aid;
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

    /// <summary>
    /// True while another controller owns board clicks and hover (a hero outside the combat is being walked,
    /// Rulebook §18); the action bar and keys still work.
    /// </summary>
    public Func<bool> BoardTaken { get; set; } = () => false;

    /// <summary>Redraws the turn's move highlights (the board came back from another controller); nothing when idle.</summary>
    public void Redraw()
    {
        if (IsActive)
        {
            EnterDefaultMode();
        }
    }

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

    /// <summary>Status icons: the right-hand weapon, then the action tokens, reaction, Stride points, mana, kinetic and thermal.</summary>
    private TurnStatus BuildStatus()
    {
        var self = Self;
        return new TurnStatus(
            _itemSprites.For(self.EquippedWeapon?.Id),
            $"{self.Definition.Name}: {TooltipText.ForWeapon(self)}",
            self.Resources.Tokens,
            _engine.State.Rules.TokensPerTurn,
            self.HasReaction,
            self.Resources.MovePoints,
            self.StridePerToken,
            self.Mana,
            self.Kinetic,
            self.Thermal);
    }

    /// <summary>
    /// The REACTIONS column (PROJECT_SPEC §5): the opportunity attack (when the unit has a melee attack), then its reaction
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
                new CostLine(AbilityCost.Reaction),
                null,
                !_toggles.IsOff(_unit, key),
                self.CanReact,
                $"{ready}\nStrike an enemy that walks out of your melee reach ({attack.Name}).",
                IsOpportunityAttack: true));
        }

        foreach (var spell in self.Definition.KnownSpells.Where(a => a.IsReaction))
        {
            var cost = spell.Spell!.Cost.Plan(self, _engine.State);
            icons.Add(new ReactionIcon(
                spell.Id.Value,
                spell.Name,
                CostLine.For(spell, self, _engine.State),
                _abilityIcons.GetValueOrDefault(spell.Id.Value),
                !_toggles.IsOff(_unit, spell.Id.Value),
                self.CanReact && cost.IsAffordable,
                $"{(cost.IsAffordable ? ready : TooltipText.ForCost(cost))} · offered {TooltipText.ForTrigger(spell.Spell)}"
                    + $"\n{TooltipText.ForAbility(spell, withName: false)}"));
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

    /// <summary>
    /// Weapon | Kinetic | Thermal | Electric | Flow | Matter | Gravity | Light | Chemistry groups (PROJECT_SPEC §5); a disabled button's tooltip
    /// says why.
    /// </summary>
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
            new ActionGroup("Weapon", Group(a => a.IsAttack)),
            new ActionGroup(
                "Kinetic", Group(a => a.Spell?.School == SpellSchool.Kinetic && !a.IsReaction), _actionBar.KineticIcon),
            new ActionGroup(
                "Thermal", Group(a => a.Spell?.School == SpellSchool.Thermal && !a.IsReaction), _actionBar.ThermalNeutralIcon),
            new ActionGroup(
                "Electric", Group(a => a.Spell?.School == SpellSchool.Electric && !a.IsReaction), _actionBar.ElectricIcon),
            new ActionGroup(
                "Flow", Group(a => a.Spell?.School == SpellSchool.Flow && !a.IsReaction), _actionBar.FlowIcon),
            new ActionGroup(
                "Matter", Group(a => a.Spell?.School == SpellSchool.Matter && !a.IsReaction), _actionBar.MatterIcon),
            new ActionGroup(
                "Gravity", Group(a => a.Spell?.School == SpellSchool.Gravity && !a.IsReaction), _actionBar.GravityIcon),
            new ActionGroup(
                "Light", Group(a => a.Spell?.School == SpellSchool.Light && !a.IsReaction), _actionBar.LightIcon),
            new ActionGroup(
                "Chemistry", Group(a => a.Spell?.School == SpellSchool.Chemistry && !a.IsReaction), _actionBar.ChemistryIcon),
        ];
    }

    /// <summary>
    /// The ability's own icon (weapon abilities by weapon + ability id); a weapon ability without one shows the weapon;
    /// the unarmed Strike (Rulebook §8.1) the fist.
    /// </summary>
    private Texture2D? IconFor(Unit self, AbilityDefinition ability)
    {
        if (ability.Id == _engine.State.Rules.UnarmedStrike.Id)
        {
            return _actionBar.UnarmedIcon;
        }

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

    /// <summary>
    /// The ability's button: the cost line (<see cref="CostLine.For"/>) heads its tooltip, then the description (without
    /// the name), the loaded ammunition and, when disabled, why first.
    /// </summary>
    private ActionButton ToButton(Unit self, AbilityDefinition ability, int index)
    {
        var description = TooltipText.ForAbility(ability, withName: false);
        var cost = CostLine.For(ability, self, _engine.State);
        var loaded = ability.Ammunition is { } type ? self.Inventory.AmmunitionFor(type) : null;
        var ammunitionIcon = _itemSprites.For(loaded?.Id);
        if (loaded is not null)
        {
            description += $"\nLoaded: {TooltipText.ForAmmunition(self)}"
                + (loaded.OnHit.Count > 0 ? $"\n{TooltipText.ForItem(loaded)}" : "");
        }

        ActionButton Usable() => new(index, ability.Name, cost, true, description, AmmunitionIcon: ammunitionIcon);
        ActionButton Refused(string reason) =>
            new(index, ability.Name, cost, false, $"{reason}\n{description}", AmmunitionIcon: ammunitionIcon);

        if (SpentReason(self, ability) is { } spent)
        {
            return Refused(TooltipText.ForReason(spent));
        }

        if (ability.Ammunition is not null && loaded is null)
        {
            return Refused(TooltipText.ForReason(ValidationReason.NoAmmunition));
        }

        if (ability.Delivery == Delivery.Ranged && !Crpg.Core.Conditions.ConditionRules.AllowsRangedAttacks(self.Conditions))
        {
            return Refused(TooltipText.ForReason(ValidationReason.Blinded)); // in steam (Rulebook §4.9)
        }

        if (_engine.PreviewCost(_unit, ability.Id) is not { } plan)
        {
            return Usable();
        }

        if (ability.Spell?.Effects.Any(e => e is ThermalTransferEffect) == true && self.Thermal.Value == 0)
        {
            return Refused(TooltipText.ForReason(ValidationReason.NoThermalToMove));
        }

        if (!plan.IsAffordable)
        {
            return Refused(ability.Spell?.Cost switch
            {
                ThermalAndManaCost thermal when plan.Reason is ValidationReason.TooCold or ValidationReason.TooWarm =>
                    TooltipText.ForThermalShortfall(thermal),
                WaterAndManaCost water when plan.Reason == ValidationReason.NotEnoughWater =>
                    TooltipText.ForWaterShortfall(water, _engine.State.Rules.Magic.WaterReach),
                StoneAndManaCost stone when plan.Reason == ValidationReason.NotEnoughStone =>
                    $"{TooltipText.ForReason(ValidationReason.NotEnoughStone)} (needs {stone.Stone} cells within 1)",
                RubbleAndManaCost rubble when plan.Reason == ValidationReason.NotEnoughRubble =>
                    $"{TooltipText.ForReason(ValidationReason.NotEnoughRubble)} (needs {rubble.Rubble} cells within 1)",
                _ => TooltipText.ForCost(plan),
            });
        }

        return Usable();
    }

    /// <summary>Why the ability's action tokens can't be paid now; null when they can.</summary>
    private static ValidationReason? SpentReason(Unit self, AbilityDefinition ability) =>
        !ability.IsReaction && self.Resources.Tokens < self.TokenCost(ability) ? ValidationReason.NoTokensLeft : null;

    private bool IsActive => _pending is not null;

    private AbilityDefinition? SelectedAbility => _abilityIndex is { } i ? Self.Abilities[i] : null;

    private void EnterDefaultMode()
    {
        _abilityIndex = null;
        _firstTarget = null;
        _pickCenter = null;
        _pickSecond = null;
        _picked.Clear();
        _highlights.ShowStoneSources([]);
        _actionBar.SetSelected(null);
        Mode = Self.Resources is { MovePoints: 0, Tokens: 0 } ? InputMode.Idle : InputMode.Move;
        _reachable = Mode == InputMode.Move ? _engine.GetReachable(_unit) : null;
        _highlights.ShowReachable(BoardTaken() ? [] : _reachable?.Cells.ToList() ?? []);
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
        _firstTarget = null;
        _pickCenter = null;
        _pickSecond = null;
        _picked.Clear();
        _highlights.ShowPicked([]);
        _actionBar.SetSelected(index);
        Mode = InputMode.Targeting;
        _highlights.ShowTargeting(_engine.GetTargetingArea(_unit, Self.Abilities[index].Id));
        var cost = _engine.PreviewCost(_unit, Self.Abilities[index].Id);
        _highlights.ShowWaterSources(cost?.WaterCells ?? []);
        _highlights.ShowStoneSources(cost is null ? [] : [.. cost.StoneCells, .. cost.RubbleCells]); // suggested stone / rubble
        UpdateHover();
    }

    private void OnCancel()
    {
        if (!IsActive || BoardTaken())
        {
            return;
        }

        if (_inventory.IsOpen)
        {
            _inventory.Close();
        }
        else if (Mode == InputMode.Targeting && _pickCenter is not null && SelectedAbility is { } picking)
        {
            _pickCenter = null; // back to choosing the target cell
            _pickSecond = null;
            _firstTarget = null;
            _picked.Clear();
            _highlights.ShowPicked([]);
            _highlights.ShowStoneSources(
                _engine.PreviewCost(_unit, picking.Id) is { } shown ? [.. shown.StoneCells, .. shown.RubbleCells] : []);
            _highlights.ShowTargeting(_engine.GetTargetingArea(_unit, picking.Id));
            UpdateHover();
        }
        else if (Mode == InputMode.Targeting && _firstTarget is not null && SelectedAbility is { } pair)
        {
            _firstTarget = null; // back to picking the first target
            _highlights.ShowTargeting(_engine.GetTargetingArea(_unit, pair.Id));
            UpdateHover();
        }
        else if (Mode == InputMode.Targeting)
        {
            EnterDefaultMode();
        }
    }

    /// <summary>I key or the bag button: the inventory opens only while the player is being asked for a command (Rulebook §8).</summary>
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
        if (!IsActive || BoardTaken())
        {
            return;
        }

        if (Mode != InputMode.Targeting && _engine.State.UnitAt(cell) is { IsDowned: true } downed
            && downed.Faction == Self.Faction && downed.Id != _unit)
        {
            OpenAid(downed, cell);
        }
        else if (Mode == InputMode.Move && _reachable?.CanReach(cell) == true)
        {
            Complete(new MoveCommand(_unit, cell));
        }
        else if (Mode == InputMode.Targeting && _pickCenter is null && SelectedAbility is { } pair && IsTwoStep(pair))
        {
            if (_firstTarget is { } first)
            {
                if (HasStonePick(pair) && _engine.Validate(new UseAbilityCommand(_unit, pair.Id, first, cell)).IsValid)
                {
                    _pickSecond = cell; // Ground Slide: now its stone
                    PickOrCast(pair, _engine.GetMaxChosenCells(_unit, pair.Id), first);
                    return;
                }

                Complete(new UseAbilityCommand(_unit, pair.Id, first, cell));
            }
            else if (_engine.Validate(new UseAbilityCommand(_unit, pair.Id, cell)).Reason
                == ValidationReason.SecondTargetMissing)
            {
                _firstTarget = cell; // now pick the second target
                _highlights.ShowTargeting(_engine.GetSecondTargetingArea(_unit, pair.Id, cell));
                UpdateHover();
            }
        }
        else if (Mode == InputMode.Targeting && SelectedAbility is { } boil
            && (boil.Spell?.Effects.OfType<ICellChoice>().Any() == true || HasStonePick(boil) || IsChargeSpell(boil)))
        {
            PickOrCast(boil, _engine.GetMaxChosenCells(_unit, boil.Id), cell);
        }
        else if (Mode == InputMode.Targeting && SelectedAbility is { } ability)
        {
            Complete(new UseAbilityCommand(_unit, ability.Id, cell));
        }
    }

    /// <summary>
    /// Flashpoint (Rulebook §12.3), Condense and Draw Water (§13): the first click picks the target cell; if there are
    /// cells to pick (the area's wet cells to boil, dry cells beside the target to wet), the player then clicks up to
    /// <paramref name="max"/> of them (a second click unpicks) and casts by clicking the target cell again or by picking
    /// the last one. Escape goes back to the target.
    /// </summary>
    private void PickOrCast(AbilityDefinition spell, int max, GridPos cell)
    {
        if (_pickCenter is not { } center)
        {
            if (!_engine.Validate(new UseAbilityCommand(_unit, spell.Id, cell, _pickSecond)).IsValid)
            {
                return;
            }

            var choosable = _engine.GetChoosableCells(_unit, spell.Id, cell);
            if (choosable.Count == 0 || (IsChargeSpell(spell) && choosable.Count == 1)) // one Charged: nothing to pick
            {
                Complete(new UseAbilityCommand(_unit, spell.Id, cell, _pickSecond));
                return;
            }

            _pickCenter = cell;
            _picked.Clear();
            _highlights.ShowTargeting(new TargetingArea([], [], choosable));
            _highlights.ShowPicked([]);
            UpdateHover();
            return;
        }

        if (cell != center && _engine.GetChoosableCells(_unit, spell.Id, center).Contains(cell))
        {
            if (!_picked.Remove(cell))
            {
                _picked.Add(cell);
            }

            _highlights.ShowPicked(_picked.ToList());
            if (HasStonePick(spell))
            {
                var preview = _engine.PreviewCost(_unit, spell.Id, _picked.ToList());
                _highlights.ShowStoneSources((IsRubbleSpell(spell) ? preview?.RubbleCells : preview?.StoneCells) ?? []);
            }

            UpdateHover();
            if (_picked.Count < max)
            {
                return;
            }
        }
        else if (cell != center)
        {
            return;
        }

        Complete(new UseAbilityCommand(_unit, spell.Id, center, _pickSecond, _picked.ToList()));
    }

    /// <summary>A spell whose stone cells (Matter, Rulebook §16) or rubble cells (Refine, §17) the player picks.</summary>
    private static bool IsStoneSpell(AbilityDefinition ability) =>
        ability.Spell?.Cost is StoneAndManaCost or RubbleAndManaCost;

    /// <summary>Refine: the cells picked are rubble (Rulebook §17).</summary>
    private static bool IsRubbleSpell(AbilityDefinition ability) => ability.Spell?.Cost is RubbleAndManaCost;

    /// <summary>Whether the player picks this spell's stone cells (a Matter spell with stone).</summary>
    private static bool HasStonePick(AbilityDefinition ability) => IsStoneSpell(ability);

    /// <summary>A spell whose paying Charged unit the player may pick (Light, Rulebook §15).</summary>
    private static bool IsChargeSpell(AbilityDefinition ability) => ability.Spell?.Cost is ChargedAndManaCost;

    /// <summary>A spell with a second click: Conduit Line's second unit (Rulebook §14), Ground Slide's destination (§16).</summary>
    private static bool IsTwoStep(AbilityDefinition ability) =>
        ability.Spell is { SecondTarget: true } || ability.Spell?.Effects.Any(e => e is GroundSlideEffect) == true;

    private void UpdateHover()
    {
        if (BoardTaken())
        {
            return;
        }

        var cell = _input.HoveredCell;
        _highlights.ShowHover(IsActive ? cell : null);
        _highlights.ShowPath([]);
        _highlights.ShowArea([]);
        _highlights.ShowSightLine(null, null);
        _tooltip.HideText();
        if (!IsActive || cell is not { } hovered)
        {
            return;
        }


        var unitThere = _engine.State.UnitAt(hovered) is { IsHidden: false } seen ? seen : null; // ambushers stay unseen
        if (Mode == InputMode.Targeting && _pickCenter is not null && SelectedAbility is { Spell.Area: null } picker)
        {
            _tooltip.ShowText(IsChargeSpell(picker) ? TooltipText.ForChargePicking()
                : IsRubbleSpell(picker)
                ? TooltipText.ForRubblePicking(_picked.Count, _engine.GetMaxChosenCells(_unit, picker.Id))
                : IsStoneSpell(picker)
                ? TooltipText.ForStonePicking(_picked.Count, _engine.GetMaxChosenCells(_unit, picker.Id))
                : TooltipText.ForPicking(_picked.Count, _engine.GetMaxChosenCells(_unit, picker.Id)));
        }
        else if (Mode == InputMode.Targeting && SelectedAbility is { Spell.Area: not null } area)
        {
            var center = _pickCenter ?? hovered; // while picking cells, the area stays on its target
            var cells = _engine.GetAreaCells(_unit, area.Id, center);
            _highlights.ShowArea(cells);
            var valid = _engine.Validate(new UseAbilityCommand(_unit, area.Id, center));
            var picking = _pickCenter is null ? ""
                : IsChargeSpell(area) ? $"\n{TooltipText.ForChargePicking()}"
                : IsStoneSpell(area)
                    ? $"\n{TooltipText.ForStonePicking(_picked.Count, _engine.GetMaxChosenCells(_unit, area.Id))}"
                    : $"\n{TooltipText.ForPicking(_picked.Count, _engine.GetMaxChosenCells(_unit, area.Id))}";
            _tooltip.ShowText(valid.IsValid
                ? TooltipText.ForArea(Self, area, _engine.PreviewArea(_unit, area.Id, center), _engine.State) + picking
                : TooltipText.ForReason(valid.Reason));
        }
        else if (Mode == InputMode.Targeting && SelectedAbility is { } pair && IsTwoStep(pair))
        {
            ShowPairHover(pair, hovered, unitThere);
        }
        else if (Mode == InputMode.Targeting && SelectedAbility is { Spell.JumpRange: > 0 } chain && unitThere is not null)
        {
            var jumps = _engine.PreviewChain(_unit, chain.Id, hovered);
            _highlights.ShowArea(jumps.Select(j => _engine.State.GetUnit(j.To).Position).ToList());
            var preview = TooltipText.ForAttack(unitThere, _engine.PreviewAbility(_unit, chain.Id, hovered), ability: chain);
            _tooltip.ShowText(jumps.Count == 0 ? preview : $"{preview}\n{TooltipText.ForChain(Self, jumps, _engine.State)}");
        }
        else if (Mode == InputMode.Targeting && SelectedAbility is { TargetRule: TargetRule.Cell, Spell.Area: null } cellSpell
            && unitThere is null)
        {
            ShowCellHover(cellSpell, hovered);
        }
        else if (Mode == InputMode.Targeting && SelectedAbility is { } ability && unitThere is not null)
        {
            var onHit = ability.Ammunition is null
                ? ""
                : TooltipText.ForOnHit(Self.EquippedAmmunition?.Item as AmmunitionDefinition, unitThere);
            _tooltip.ShowText(TooltipText.ForAttack(
                unitThere, _engine.PreviewAbility(_unit, ability.Id, hovered), onHit, ability));
        }
        else if (Mode == InputMode.Move && _reachable?.TryGetPath(hovered) is { } path)
        {
            var threats = _engine.PreviewMove(_unit, hovered);
            _highlights.ShowPath(path.Cells, threats.Select(t => t.From).ToList());
            var move = TooltipText.ForMove(path.Cost, StrideSteps.For(Self, _engine.State.Map, path.Cells, _engine.State.Rules.Terrain.RubbleCostMultiplier));
            var terrain = TooltipText.ForTerrain(_engine.State, hovered);
            _tooltip.ShowText((threats.Count == 0
                ? move
                : $"{move}\n{TooltipText.ForOpportunityAttacks(threats.Select(t => _engine.State.GetUnit(t.Reactor)))}")
                + (terrain.Length > 0 ? $"\n{terrain}" : ""));
        }
        else if (unitThere is not null)
        {
            var terrain = TooltipText.ForTerrain(_engine.State, hovered);
            _tooltip.ShowText(TooltipText.ForUnit(unitThere) + (terrain.Length > 0 ? $"\n{terrain}" : ""));
        }
        else if (Mode != InputMode.Targeting)
        {
            _tooltip.ShowText(TooltipText.ForTerrain(_engine.State, hovered)); // empty hides
        }

        ShowSightLine(hovered);
    }

    /// <summary>
    /// Hover on an empty cell while targeting a cell spell without an area (walls, Condense, Draw Water, Boil,
    /// Quicklime): a wall's cells are outlined, any other spell its cell; the tooltip names the spell and its cost, or why
    /// it can't be cast there. In-range cells only, so the range border stays readable.
    /// </summary>
    private void ShowCellHover(AbilityDefinition spell, GridPos hovered)
    {
        if (!_engine.GetAbilityRangeCells(_unit, spell.Id).Contains(hovered))
        {
            return;
        }

        var valid = _engine.Validate(new UseAbilityCommand(_unit, spell.Id, hovered));
        var wall = _engine.GetWallCells(_unit, spell.Id, hovered);
        if (valid.IsValid)
        {
            _highlights.ShowArea(wall.Count > 0 ? wall : [hovered]);
        }

        _tooltip.ShowText(TooltipText.ForCell(
            spell, valid.Reason, _engine.PreviewCost(_unit, spell.Id), Math.Max(wall.Count, 1)));
    }

    /// <summary>
    /// Targeting a ranged ability that needs line of sight (PROJECT_SPEC §5): a line from the unit to <paramref name="hovered"/>
    /// when it is a valid target; for an in-range cell without line of sight, a red line that stops at the blocker and
    /// "No direct line of sight" (unless a preview already explains it). Two-target spells keep their own preview.
    /// </summary>
    private void ShowSightLine(GridPos hovered)
    {
        if (Mode != InputMode.Targeting || _pickCenter is not null
            || SelectedAbility is not { Delivery: Delivery.Ranged, RequiresLineOfSight: true } ability
            || ability.Spell?.SecondTarget == true)
        {
            return;
        }

        if (_engine.Validate(new UseAbilityCommand(_unit, ability.Id, hovered)).IsValid)
        {
            _highlights.ShowSightLine(Self.Position, hovered);
        }
        else if (_engine.GetAbilityRangeCells(_unit, ability.Id).Contains(hovered)
            && _engine.GetSightBlocker(_unit, ability.Id, hovered) is { } blocker)
        {
            _highlights.ShowSightLine(Self.Position, hovered, blocker);
            if (!_tooltip.Visible)
            {
                _tooltip.ShowText(TooltipText.ForReason(ValidationReason.NoLineOfSight));
            }
        }
    }

    /// <summary>
    /// Hover while targeting a two-target spell (Rulebook §14): before the first pick, the unit's preview (or "pick
    /// the first target"); after it, the first target stays marked and Conduit Line shows its line to the hovered unit.
    /// </summary>
    private void ShowPairHover(AbilityDefinition pair, GridPos hovered, Unit? unitThere)
    {
        if (_firstTarget is not { } first)
        {
            if (unitThere is not null)
            {
                var preview = _engine.PreviewAbility(_unit, pair.Id, hovered);
                _tooltip.ShowText(preview.Reason == ValidationReason.SecondTargetMissing
                    ? $"{unitThere.Definition.Name}: first target — then pick the second"
                    : TooltipText.ForAttack(unitThere, preview, ability: pair));
            }

            return;
        }

        if (pair.Spell!.Effects.OfType<GroundSlideEffect>().FirstOrDefault() is { } slide)
        {
            // Ground Slide (Rulebook §16): the straight path to the hovered destination, when it is one
            var carried = _engine.State.UnitAt(first);
            var path = carried is null ? null : GroundSlide.Path(_engine.State, carried, hovered, slide.Cells);
            _highlights.ShowArea(path ?? [first]);
            _tooltip.ShowText(path is null
                ? TooltipText.ForReason(ValidationReason.InvalidDestination)
                : $"Slide {path.Count - 1} {(path.Count == 2 ? "cell" : "cells")} here — then pick the stone");
            return;
        }

        var line = pair.Spell.Conductor is not null && hovered != first
            ? BattleEngine.GetConduitLineCells(first, hovered)
            : [first];
        _highlights.ShowArea(line);
        if (unitThere is not null)
        {
            _tooltip.ShowText(TooltipText.ForAttack(
                unitThere, _engine.PreviewAbility(_unit, pair.Id, first, hovered), ability: pair));
        }
    }

    /// <summary>
    /// A click on a Downed ally (Rulebook §3.3): a menu with Stabilize and Administer; a disabled entry says why.
    /// </summary>
    private void OpenAid(Unit downed, GridPos cell)
    {
        var options = Self.Abilities.Where(a => a.IsAid).Select(ability =>
        {
            var command = new UseAbilityCommand(_unit, ability.Id, cell);
            var reason = _engine.Validate(command).Reason;
            var tooltip = reason == ValidationReason.None
                ? TooltipText.ForAbility(ability, withName: false)
                : TooltipText.ForReason(reason);
            return new AidMenu.Option(
                $"{ability.Name} {TooltipText.ForTokens(ability.Tokens)}", reason == ValidationReason.None, tooltip,
                () => Complete(command));
        }).ToList();
        _aid.Open($"{downed.Definition.Name} · Downed · Bleeding {downed.Bleeding}", options);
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
