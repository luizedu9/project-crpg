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
    private GridPos? _firstTarget; // a two-target spell's first pick (Forked Spark, Orbit Lock; Rulebook §11, §14)
    private bool _confirming; // a spell on oneself with a range, waiting for Done (Grid Collapse, Capacitor)
    private GridPos? _pickCenter; // the target while the player picks cells (Flashpoint, Wind, a Draw; Rulebook §12, §13)
    private readonly List<GridPos> _picked = [];
    private string? _option; // the choice picked at the target (Transmute, Transpose; Rulebook §17)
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
        _inventory.ItemSelected += EquipFromInventory;
        _inventory.ItemUsed += id => CompleteFromInventory(new UseItemCommand(_unit, id));
        _inventory.SlotSelected += slot => CompleteFromInventory(new UnequipItemCommand(_unit, (EquipmentSlot)slot));
        input.CellHovered += _ => UpdateHover();
        input.CellClicked += cell => OnCellClicked(BattleInput.ToGridPos(cell));
        input.CancelRequested += OnCancel;
        input.EndTurnRequested += () => Complete(new EndTurnCommand(_unit));
        _actionBar.AbilitySelected += OnAbilitySelected;
        _actionBar.EndTurnPressed += () => Complete(new EndTurnCommand(_unit));
        _actionBar.DonePressed += OnDone;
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

    /// <summary>
    /// Sends <paramref name="command"/> (a cheat from the F2 console, PROJECT_SPEC §4.12) as this turn's command when one is
    /// being requested and it is valid; false otherwise.
    /// </summary>
    public bool Submit(ICommand command)
    {
        if (!IsActive || !_engine.Validate(command).IsValid)
        {
            return false;
        }

        Complete(command);
        return true;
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

    /// <summary>Status icons: the right-hand weapon, then the action tokens, reaction, Stride points, mana, kinetic and Heat.</summary>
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
            Tailwind.StrideOf(_engine.State, self),
            self.Mana,
            self.HasPool(PoolKind.Kinetic) ? self.Kinetic : null,
            self.HasPool(PoolKind.Heat) ? self.Heat : null,
            self.HasPool(PoolKind.Catalyst)
                ? [
                    new ComponentStatus("Catalyst", "Ca", self.Catalyst),
                    new ComponentStatus("Solvent", "So", self.Solvent),
                    new ComponentStatus("Precipitate", "Pr", self.Precipitate),
                ]
                : null,
            self.Resources.Restored);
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

        foreach (var spell in self.KnownSpells.Where(a => a.IsReaction))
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
    /// Weapon | Kinetic | Thermal | Electric | Atmosphere | Gravity | Waves | Chemistry | Matter groups (PROJECT_SPEC §5); a disabled button's tooltip
    /// says why.
    /// </summary>
    private List<ActionGroup> BuildActionGroups()
    {
        var self = Self;
        var buttons = self.Abilities
            .Select((ability, index) => (ability, button: ToButton(self, ability, index) with { Icon = IconFor(self, ability), Tier = ability.Spell?.Tier ?? 0 }))
            .ToList();
        List<ActionButton> Group(Func<AbilityDefinition, bool> filter) =>
            buttons.Where(b => filter(b.ability)).Select(b => b.button).ToList();
        return
        [
            new ActionGroup("Weapon", Group(a => a.IsAttack)),
            new ActionGroup(
                "Kinetic", Group(a => a.Spell?.School == SpellSchool.Kinetic && !a.IsReaction), _actionBar.KineticIcon),
            new ActionGroup(
                "Thermal", Group(a => a.Spell?.School == SpellSchool.Thermal && !a.IsReaction), _actionBar.ThermalIcon),
            new ActionGroup(
                "Electric", Group(a => a.Spell?.School == SpellSchool.Electric && !a.IsReaction), _actionBar.ElectricIcon),
            new ActionGroup(
                "Atmosphere", Group(a => a.Spell?.School == SpellSchool.Atmosphere && !a.IsReaction),
                _actionBar.AtmosphereIcon),
            new ActionGroup(
                "Gravity", Group(a => a.Spell?.School == SpellSchool.Gravity && !a.IsReaction), _actionBar.GravityIcon),
            new ActionGroup(
                "Waves", Group(a => a.Spell?.School == SpellSchool.Waves && !a.IsReaction), _actionBar.WavesIcon),
            new ActionGroup(
                "Chemistry", Group(a => a.Spell?.School == SpellSchool.Chemistry && !a.IsReaction), _actionBar.ChemistryIcon),
            new ActionGroup(
                "Matter", Group(a => a.Spell?.School == SpellSchool.Matter && !a.IsReaction),
                _actionBar.MatterIcon),
        ];
    }

    /// <summary>
    /// The ability's own icon (weapon abilities by weapon + ability id); a weapon ability without one shows the weapon;
    /// the unarmed Strike (Rulebook §8.1) the fist.
    /// </summary>
    private Texture2D? IconFor(Unit self, AbilityDefinition ability) => AbilityIcon.For(
        self, ability, _engine.State.Rules.UnarmedStrike.Id, _actionBar.UnarmedIcon, _abilityIcons, _itemSprites.For);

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

        if (ability.IsSpell && Waves.IsSilenced(_engine.State, self))
        {
            return Refused(TooltipText.ForReason(ValidationReason.Silenced)); // Silenced or in a Hush (Rulebook §15)
        }

        if (ability.Delivery == Delivery.Ranged && ability.Spell is not { Sound: true }
            && !Crpg.Core.Conditions.ConditionRules.AllowsRangedAttacks(self.Conditions))
        {
            return Refused(TooltipText.ForReason(ValidationReason.Blinded)); // in steam (Rulebook §4.9); sound is cast (§15)
        }

        if (_engine.PreviewCost(_unit, ability.Id) is not { } plan)
        {
            return Usable();
        }

        if (!plan.IsAffordable)
        {
            return Refused(TooltipText.ForCost(plan));
        }

        return Usable();
    }

    /// <summary>
    /// Why the ability can't be used again this turn: its action tokens can't be paid, or the spell was already cast
    /// (Rulebook §9.2); null when it can.
    /// </summary>
    private ValidationReason? SpentReason(Unit self, AbilityDefinition ability) =>
        ability.IsReaction ? null
        : (ability.IsAttack ? self.Resources.Tokens : self.Resources.FreeTokens) < self.TokenCost(ability)
            ? ValidationReason.NoTokensLeft
        : ability.IsSpell && _engine.State.Phase != BattlePhase.Exploring && _engine.State.Rules.Magic.SpellOncePerTurn
            && self.Resources.HasCast(ability.Id) && !self.GodMode // god mode casts it again (PROJECT_SPEC §4.12)
            ? ValidationReason.SpellAlreadyCast
        : null;

    private bool IsActive => _pending is not null;

    private AbilityDefinition? SelectedAbility => _abilityIndex is { } i ? Self.Abilities[i] : null;

    private void EnterDefaultMode()
    {
        _abilityIndex = null;
        _firstTarget = null;
        _pickCenter = null;
        _confirming = false;
        _option = null;
        _picked.Clear();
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
        _confirming = false;
        _option = null;
        _picked.Clear();
        _highlights.ShowPicked([]);
        _actionBar.SetSelected(index);
        Mode = InputMode.Targeting;
        _highlights.ShowTargeting(_engine.GetTargetingArea(_unit, Self.Abilities[index].Id));
        UpdateHover();
        if (Self.Abilities[index] is { TargetRule: TargetRule.Self } own && HasSelfRange(own))
        {
            _confirming = true; // its range shows; Done (or a click on oneself) casts it
            _pickCenter = Self.Position;
            UpdateHover();
        }
        else if (Self.Abilities[index].TargetRule == TargetRule.Self)
        {
            OnCellClicked(Self.Position); // a spell on oneself casts at once (or goes on to its picks)
        }
    }

    /// <summary>A spell on oneself that reaches other cells: an area around the caster, or a Draw's reach (Capacitor).</summary>
    private static bool HasSelfRange(AbilityDefinition ability) =>
        ability.Spell is { } spell && (spell.Area is not null || spell.Cost is ChargeCost);

    /// <summary>
    /// The cells a spell on oneself reaches (<see cref="HasSelfRange"/>): its area, or every cell within its Draw's reach.
    /// </summary>
    private List<GridPos> SelfRange(AbilityDefinition ability)
    {
        var center = Self.Position;
        if (ability.Spell?.Area is not null)
        {
            return _engine.GetAreaCells(_unit, ability.Id, center).ToList();
        }

        var reach = ability.Spell?.Cost is ChargeCost charge ? charge.Reach : 0;
        var map = _engine.State.Map;
        var cells = new List<GridPos>();
        for (var y = center.Y - reach; y <= center.Y + reach; y++)
        {
            for (var x = center.X - reach; x <= center.X + reach; x++)
            {
                var cell = new GridPos(x, y);
                if (map.Contains(cell) && Octagonal.Distance(center, cell) <= reach)
                {
                    cells.Add(cell);
                }
            }
        }

        return cells;
    }

    /// <summary>The Done button: cast the spell being picked for with the picks so far.</summary>
    private void OnDone()
    {
        if (IsActive && Mode == InputMode.Targeting && _pickCenter is { } center && SelectedAbility is { } spell)
        {
            Complete(PickedCommand(spell, center));
        }
    }

    /// <summary>The cast of <paramref name="spell"/> at <paramref name="center"/> with the cells picked so far.</summary>
    private UseAbilityCommand PickedCommand(AbilityDefinition spell, GridPos center) =>
        new(_unit, spell.Id, center, null, _picked.ToList(), _option);

    /// <summary>
    /// The cells the player may click while picking for <paramref name="spell"/>: the picked ones (to unpick) and the
    /// choosable ones that keep the picks one connected group where the spell needs it (Solidify, Transpose; Rulebook §17).
    /// </summary>
    private List<GridPos> Pickable(AbilityDefinition spell, GridPos center) =>
        _engine.GetChoosableCells(_unit, spell.Id, center, _option)
            .Where(c => _picked.Contains(c)
                || _engine.Validate(new UseAbilityCommand(_unit, spell.Id, center, null, [.. _picked, c], _option)).Reason
                    != ValidationReason.NotConnected)
            .ToList();

    /// <summary>The Done button: shown while picking, enabled when the picks so far can be cast.</summary>
    private void RefreshDone()
    {
        if (!IsActive || Mode != InputMode.Targeting || _pickCenter is not { } center || SelectedAbility is not { } spell)
        {
            _actionBar.ShowDone(false);
            return;
        }

        var valid = _engine.Validate(PickedCommand(spell, center));
        _actionBar.ShowDone(true, valid.IsValid, TooltipText.ForReason(valid.Reason));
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
        else if (Mode == InputMode.Targeting && _confirming)
        {
            EnterDefaultMode(); // a spell on oneself has no target to go back to
        }
        else if (Mode == InputMode.Targeting && _pickCenter is not null && SelectedAbility is { } picking)
        {
            _pickCenter = null; // back to choosing the target cell
            _option = null;
            _firstTarget = null;
            _picked.Clear();
            _highlights.ShowPicked([]);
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
        else if (Mode == InputMode.Targeting && _confirming && SelectedAbility is { } own
            && own.Spell?.Effects.OfType<ICellChoice>().Any() != true)
        {
            if (cell == Self.Position)
            {
                Complete(PickedCommand(own, cell)); // like Done
            }
        }
        else if (Mode == InputMode.Targeting && _pickCenter is null && SelectedAbility is { } pair && IsTwoStep(pair))
        {
            if (_firstTarget is { } first)
            {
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
            && (boil.Spell?.Effects.OfType<ICellChoice>().Any() == true || IsChargeSpell(boil)
                || SpellOptions.Offers(boil)))
        {
            PickOrCast(boil, _engine.GetMaxChosenCells(_unit, boil.Id), cell);
        }
        else if (Mode == InputMode.Targeting && SelectedAbility is { } ability)
        {
            Complete(new UseAbilityCommand(_unit, ability.Id, cell));
        }
    }

    /// <summary>
    /// Flashpoint (Rulebook §12), Wind (§13), a Draw (§9.7): the first click picks the target cell; if there are
    /// cells to pick (the area's wet cells to boil, clouds to move, Charged units to draw from), the player then clicks up to
    /// <paramref name="max"/> of them (a second click unpicks) and casts with Done, by clicking the target cell again or by picking
    /// the last one. Escape goes back to the target. A spell with options (Transmute, Transpose; Rulebook §17)
    /// first asks which one in a menu when the target offers more than one.
    /// </summary>
    private void PickOrCast(AbilityDefinition spell, int max, GridPos cell)
    {
        if (_pickCenter is not { } center)
        {
            if (SpellOptions.Offers(spell) && _option is null)
            {
                var options = _engine.GetSpellOptions(_unit, spell.Id, cell);
                if (options.Count > 1)
                {
                    _aid.Open($"{spell.Name}: which?", options.Select(o => new AidMenu.Option(o.Label, true, "", () =>
                    {
                        _option = o.Id;
                        PickOrCast(spell, max, cell);
                    })).ToList());
                    return;
                }

                _option = options.FirstOrDefault()?.Id;
            }

            var reason = _engine.Validate(new UseAbilityCommand(_unit, spell.Id, cell, Option: _option)).Reason;
            if (reason is not (ValidationReason.None or ValidationReason.NothingChosen))
            {
                _option = null;
                return;
            }

            var choosable = _engine.GetChoosableCells(_unit, spell.Id, cell, _option);
            if (choosable.Count == 0 || (IsChargeSpell(spell) && choosable.Count <= max)) // no choice of payers
            {
                Complete(new UseAbilityCommand(_unit, spell.Id, cell, Option: _option));
                return;
            }

            _pickCenter = cell;
            _picked.Clear();
            _highlights.ShowTargeting(new TargetingArea([], [], Pickable(spell, cell)));
            _highlights.ShowPicked([]);
            UpdateHover();
            return;
        }

        if (cell != center && Pickable(spell, center).Contains(cell))
        {
            if (!_picked.Remove(cell))
            {
                _picked.Add(cell);
            }

            _highlights.ShowTargeting(new TargetingArea([], [], Pickable(spell, center)));
            _highlights.ShowPicked(_picked.ToList());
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

        Complete(PickedCommand(spell, center));
    }

    /// <summary>A spell whose paying Charged units the player may pick (Draw N, Rulebook §9.7).</summary>
    private static bool IsChargeSpell(AbilityDefinition ability) => ability.Spell?.Cost is ChargeCost;

    /// <summary>
    /// A spell with a second click: Forked Spark's or Orbit Lock's second unit (Rulebook §11, §14).
    /// </summary>
    private static bool IsTwoStep(AbilityDefinition ability) => ability.Spell is { SecondTarget: true };

    private void UpdateHover()
    {
        RefreshDone();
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
        if (IsActive && Mode == InputMode.Targeting && _confirming && SelectedAbility is { } own)
        {
            _highlights.ShowArea(SelfRange(own)); // stays while the player decides
        }

        if (!IsActive || cell is not { } hovered)
        {
            return;
        }


        var unitThere = _engine.State.UnitAt(hovered) is { IsHidden: false } seen ? seen : null; // ambushers stay unseen
        if (Mode == InputMode.Targeting && _pickCenter is not null && SelectedAbility is { Spell.Area: null } picker)
        {
            var confirm = _engine.Validate(PickedCommand(picker, _pickCenter.Value));
            _tooltip.ShowText(_confirming
                ? confirm.IsValid ? $"{picker.Name}: Done, or click yourself, to cast" : TooltipText.ForReason(confirm.Reason)
                : IsChargeSpell(picker) ? TooltipText.ForChargePicking()
                : TooltipText.ForPicking(_picked.Count, _engine.GetMaxChosenCells(_unit, picker.Id)));
        }
        else if (Mode == InputMode.Targeting && SelectedAbility is { Spell.Area: not null } area)
        {
            var center = _pickCenter ?? hovered; // while picking cells, the area stays on its target
            var cells = _engine.GetAreaCells(_unit, area.Id, center);
            _highlights.ShowArea(cells);
            var valid = _engine.Validate(new UseAbilityCommand(_unit, area.Id, center));
            var picking = _pickCenter is null ? ""
                : _confirming && area.Spell!.Effects.OfType<ICellChoice>().Any() != true ? "\nDone, or click yourself, to cast"
                : IsChargeSpell(area) ? $"\n{TooltipText.ForChargePicking()}"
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
            _highlights.ShowArea(_engine.GetReachCells(_unit, ability.Id, hovered)); // Fusion's flash, Diffusion (§17)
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
            var move = TooltipText.ForMove(path.Cost, StrideSteps.For(
                Self, _engine.State.Map, path.Cells, _engine.State.Rules.Terrain.HeavyGroundCostMultiplier,
                stride: Tailwind.StrideOf(_engine.State, Self)));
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
    /// Hover on an empty cell while targeting a cell spell without an area (Quicklime, Ball Lightning, Juggernaut):
    /// Juggernaut's charge line is outlined, any other spell its cell; the tooltip
    /// names the spell and its cost, or why it can't be cast there. In-range cells only, so the range border stays readable.
    /// </summary>
    private void ShowCellHover(AbilityDefinition spell, GridPos hovered)
    {
        if (!_engine.GetAbilityRangeCells(_unit, spell.Id).Contains(hovered))
        {
            return;
        }

        var valid = _engine.Validate(new UseAbilityCommand(_unit, spell.Id, hovered));
        if (valid.IsValid && spell.Spell?.Effects.OfType<ChargeEffect>().FirstOrDefault() is { } charge
            && SpellMoves.ChargePath(_engine.State, Self, hovered, charge.Cells) is { } line)
        {
            // Juggernaut (Rulebook §10): the charge's line and the enemies it passes
            var passed = SpellMoves.Passed(_engine.State, Self, line);
            _highlights.ShowArea(line);
            _tooltip.ShowText(TooltipText.ForCell(spell, valid.Reason, _engine.PreviewCost(_unit, spell.Id))
                + $"\nCharges {line.Count - 1} cells through "
                + (passed.Count == 0 ? "no enemy" : string.Join(", ", passed.Select(u => u.Definition.Name))));
            return;
        }

        if (valid.IsValid)
        {
            _highlights.ShowArea([hovered]);
        }

        _tooltip.ShowText(TooltipText.ForCell(spell, valid.Reason, _engine.PreviewCost(_unit, spell.Id)));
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
    /// the first target"); after it, the first target stays marked.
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

        _highlights.ShowArea([first]);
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
    /// <summary>Equips a bag item; Alembic Bracers first ask which component they raise (Rulebook §8.9).</summary>
    private void EquipFromInventory(string id)
    {
        if (_pending is not null
            && AidMenu.ComponentOptions(Self, id, c => () => CompleteFromInventory(new EquipItemCommand(_unit, id, Component: c)))
                is { } options)
        {
            _aid.Open("Raise which component?", options);
            return;
        }

        CompleteFromInventory(new EquipItemCommand(_unit, id));
    }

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
        _actionBar.ShowDone(false);
        if (command is UseAbilityCommand)
        {
            _actionBar.CloseSpellPopups(); // cast: the school popup doesn't come back next turn
        }

        _actionBar.SetInteractive(false);
        _highlights.Clear();
        _tooltip.HideText();
        _inventory.Close();
        pending.SetResult(command);
    }
}
