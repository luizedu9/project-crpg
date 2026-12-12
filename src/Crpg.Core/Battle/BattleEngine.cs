using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// The Core public API (PROJECT_SPEC §3.3): queries are pure; commands are the only way to change state, are
/// validated first, and return ordered events. Synchronous and instant.
/// </summary>
public sealed class BattleEngine
{
    private readonly BattleState _state;
    private readonly CommandValidator _validator;
    private readonly CommandExecutor _executor;

    /// <summary>
    /// Creates a battle; throws <see cref="ArgumentException"/> on a malformed setup. <paramref name="reactions"/> answers
    /// reactions without pausing when it returns a value (null policy = every reaction stops the command, Rulebook §6.1).
    /// </summary>
    public BattleEngine(BattleSetup setup, IDiceRoller dice, ReactionPolicy? reactions = null)
    {
        ArgumentNullException.ThrowIfNull(dice);
        _state = new BattleState(setup);
        _validator = new CommandValidator(_state);
        _executor = new CommandExecutor(_state, _validator, dice) { Policy = reactions };
    }

    /// <summary>Read-only view for UI and AI.</summary>
    public IReadOnlyBattleState State => _state;

    /// <summary>
    /// The reaction the last command stopped at (Rulebook §6.1), or null. While set, only a <see cref="ReactCommand"/> from
    /// its reactor is accepted; it continues the command.
    /// </summary>
    public PendingReaction? PendingReaction => _state.Pending;

    /// <summary>
    /// Every reaction offered at the moment the last command stopped at (Rulebook §6.1) — <see cref="PendingReaction"/> is its
    /// first — or null. Answer the whole group with <see cref="ReactCommand.Choose"/>: at most one per reactor, each
    /// spell once when <see cref="ReactionGroup.OneEachAbility"/>.
    /// </summary>
    public ReactionGroup? PendingReactions => _state.PendingGroup;

    /// <summary>Rolls initiative and starts the first turn; throws if already started.</summary>
    public IReadOnlyList<IBattleEvent> Start()
    {
        if (_state.Phase != BattlePhase.NotStarted)
        {
            throw new InvalidOperationException("The battle has already started.");
        }

        return _executor.Start();
    }

    /// <summary>
    /// The state as plain data for a saved game (PROJECT_SPEC §4.11); throws while a command waits on a reaction.
    /// </summary>
    public Saving.BattleSnapshot Capture() => Saving.SnapshotWriter.Capture(_state);

    /// <summary>
    /// An engine for <paramref name="setup"/> put back in the state <paramref name="snapshot"/> recorded (PROJECT_SPEC
    /// §4.11); it is not started again. <paramref name="items"/> finds an item definition by id (null = unknown). Throws
    /// <see cref="InvalidDataException"/> when the snapshot names content the setup or <paramref name="items"/> lacks.
    /// </summary>
    public static BattleEngine Restore(
        BattleSetup setup,
        Saving.BattleSnapshot snapshot,
        Func<string, Items.ItemDefinition?> items,
        IDiceRoller dice,
        ReactionPolicy? reactions = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(items);
        var engine = new BattleEngine(setup, dice, reactions);
        Saving.SnapshotReader.Apply(engine._state, snapshot, items);
        return engine;
    }

    /// <summary>
    /// The party comes in from another map of the campaign (Rulebook §18): <paramref name="party"/> — the heroes as they
    /// are now, the same units this map placed (same ids), living or not — take their places; the living stand on
    /// <paramref name="entry"/> in order (a taken cell gives the nearest free walkable one) facing
    /// <paramref name="facing"/>. Then, as after any step, an enemy that sees one of them starts a combat. Only while
    /// exploring (no combat, nothing pending); throws otherwise, or when the party doesn't match this map's heroes.
    /// </summary>
    public IReadOnlyList<IBattleEvent> Arrive(IReadOnlyList<Unit> party, IReadOnlyList<GridPos> entry, Facing facing)
    {
        ArgumentNullException.ThrowIfNull(party);
        ArgumentNullException.ThrowIfNull(entry);
        if (_state.Mode != BattleMode.Exploration || _state.Phase != BattlePhase.Exploring || _state.Pending is not null)
        {
            throw new InvalidOperationException("The party can only arrive while exploring.");
        }

        var heroes = _state.Units.Where(u => u.Faction == Faction.Player && !u.IsObject).Select(u => u.Id).ToHashSet();
        if (!heroes.SetEquals(party.Select(u => u.Id)) || party.Count != heroes.Count
            || party.Any(u => u.Faction != Faction.Player))
        {
            throw new ArgumentException("The arriving party must be exactly this map's heroes.", nameof(party));
        }

        if (entry.Count == 0 || entry.Any(c => !_state.Map.Contains(c)))
        {
            throw new ArgumentException("The entry needs at least one cell on the map.", nameof(entry));
        }

        return _executor.Arrive(party, entry, facing);
    }

    /// <summary>Cells <paramref name="unit"/> can walk to with its remaining movement, with costs and paths.</summary>
    public ReachableArea GetReachable(UnitId unit) => _validator.Reachable(_state.GetUnit(unit));

    /// <summary>
    /// Exploring (PROJECT_SPEC §4.7): every cell <paramref name="unit"/> could lead the party to, with paths — no
    /// movement limit; party members don't block.
    /// </summary>
    public ReachableArea GetExploreReachable(UnitId unit) => ExplorationSteps.Reachable(_state, _state.GetUnit(unit));

    /// <summary>
    /// The cells <paramref name="unit"/> sees now (Rulebook §18: its cone along its facing, cut by line of
    /// sight), row by row; cells that block sight are left out.
    /// </summary>
    public IReadOnlyList<GridPos> GetVisionCells(UnitId unit)
    {
        var eye = _state.GetUnit(unit);
        return Exploration.VisionCone.Cells(_state.Map, eye.Position, eye.Facing, _state.Rules.Exploration);
    }

    /// <summary>
    /// Opportunity attacks moving <paramref name="unit"/> to <paramref name="destination"/> would provoke now, along the
    /// path the move takes (Rulebook §5); empty when the cell is not reachable.
    /// </summary>
    public IReadOnlyList<OpportunityThreat> PreviewMove(UnitId unit, GridPos destination)
    {
        var mover = _state.GetUnit(unit);
        return _validator.Reachable(mover).TryGetPath(destination) is { } path
            ? OpportunityAttacks.Along(_state, mover, path.Cells)
            : [];
    }

    /// <summary>Opportunity attacks <paramref name="unit"/> would provoke walking <paramref name="path"/> (origin first) now.</summary>
    public IReadOnlyList<OpportunityThreat> GetOpportunityThreats(UnitId unit, IReadOnlyList<GridPos> path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return OpportunityAttacks.Along(_state, _state.GetUnit(unit), path);
    }

    /// <summary>
    /// The attack <paramref name="unit"/> makes opportunity attacks with now (its first melee weapon or innate attack,
    /// Rulebook §5); null when it can't make any (unarmed without an innate attack, ranged only).
    /// </summary>
    public AbilityDefinition? GetOpportunityAttack(UnitId unit) =>
        OpportunityAttacks.ReactionAttack(_state.GetUnit(unit));

    /// <summary>
    /// The cells an area spell (Rulebook §4.7) would hit if <paramref name="unit"/> cast it at <paramref name="target"/>
    /// now; empty for a spell without an area or a target on the caster's own cell.
    /// </summary>
    public IReadOnlyList<GridPos> GetAreaCells(UnitId unit, AbilityId ability, GridPos target)
    {
        var user = _state.GetUnit(unit);
        var definition = RequireAbility(user, ability);
        return definition.Spell?.Area is { } area
            && (target != user.Position || definition.TargetRule == TargetRule.Self) // Resonant Pulse: around its caster
            ? area.Cells(_state.AreaMapFor(definition), user.Position, target) // steam doesn't stop an area, walls do
            : [];
    }

    /// <summary>
    /// The cells a single-target spell of <paramref name="unit"/> reaches around the unit at <paramref name="target"/>
    /// (Rulebook §17: Fusion's flash, Diffusion's spread), row then column; empty for other spells or an empty cell.
    /// </summary>
    public IReadOnlyList<GridPos> GetReachCells(UnitId unit, AbilityId ability, GridPos target)
    {
        var user = _state.GetUnit(unit);
        return Matter.ReachCells(_state, RequireAbility(user, ability), target);
    }

    /// <summary>
    /// The cells <paramref name="unit"/> could pick for its spell cast at <paramref name="target"/> now
    /// (<see cref="CellChoices.Cells"/>: Flashpoint's wet cells of its area, Wind's clouds,
    /// a Draw's Charged units, Matter's cells), row then column; empty for spells that pick none.
    /// </summary>
    public IReadOnlyList<GridPos> GetChoosableCells(UnitId unit, AbilityId ability, GridPos target, string? option = null)
    {
        var user = _state.GetUnit(unit);
        return CellChoices.Cells(_state, user, RequireAbility(user, ability), target, option);
    }

    /// <summary>
    /// The named choices <paramref name="unit"/>'s spell offers at <paramref name="target"/> (<see cref="SpellOptions"/>:
    /// Transmute's conversions, Transpose's field; Rulebook §17); empty for other spells.
    /// </summary>
    public IReadOnlyList<SpellOption> GetSpellOptions(UnitId unit, AbilityId ability, GridPos target)
    {
        var user = _state.GetUnit(unit);
        return SpellOptions.For(_state, user, RequireAbility(user, ability), target);
    }

    /// <summary>How many cells <paramref name="unit"/> may pick for that spell now (<see cref="CellChoices.Max"/>); 0 = none.</summary>
    public int GetMaxChosenCells(UnitId unit, AbilityId ability)
    {
        var user = _state.GetUnit(unit);
        return RequireAbility(user, ability).Spell is { } spell ? CellChoices.Max(_state, user, spell) : 0;
    }

    /// <summary>Every cell within the ability's range from the unit (LOS not applied; see <see cref="PreviewAbility"/>).</summary>
    public IReadOnlyList<GridPos> GetAbilityRangeCells(UnitId unit, AbilityId ability)
    {
        var user = _state.GetUnit(unit);
        return AbilityTargeting.RangeCells(_state.Map, RequireAbility(user, ability), user.Position);
    }

    /// <summary>
    /// Range cells split by line of sight, plus the cells that are valid targets right now. A Blind unit's ranged ability
    /// has every range cell blocked (Rulebook §4.9).
    /// </summary>
    public TargetingArea GetTargetingArea(UnitId unit, AbilityId ability) => TargetingAreaFor(unit, ability);

    /// <summary>
    /// The first cell blocking the unit's line of sight to <paramref name="target"/> for this ability (on the map its
    /// delivery uses), or null when the line is clear, the ability needs no line of sight or the target is off the map.
    /// </summary>
    public GridPos? GetSightBlocker(UnitId unit, AbilityId ability, GridPos target)
    {
        var user = _state.GetUnit(unit);
        var definition = RequireAbility(user, ability);
        return !definition.RequiresLineOfSight || !_state.Map.Contains(target) || Warp.Curves(_state, user, definition)
            ? null
            : LineOfSight.FirstBlocker(_state.MapFor(definition.Delivery), user.Position, target);
    }

    private TargetingArea TargetingAreaFor(UnitId unit, AbilityId ability)
    {
        var user = _state.GetUnit(unit);
        var definition = RequireAbility(user, ability);
        var cells = AbilityTargeting.RangeCells(_state.Map, definition, user.Position);
        var blinded = definition.Delivery == Delivery.Ranged && definition.Spell is not { Sound: true }
            && !Conditions.ConditionRules.AllowsRangedAttacks(user.Conditions); // Blind in steam: sees nothing to shoot
        var visible = blinded ? [] : cells
            .Where(c => !definition.RequiresLineOfSight || Warp.Curves(_state, user, definition)
                || LineOfSight.HasLineOfSight(_state.MapFor(definition), user.Position, c))
            .ToList();
        var blocked = cells.Except(visible).ToList();
        var affordable = definition.Spell?.Cost.Plan(user, _state).IsAffordable ?? true;
        var valid = cells.Where(c => Validate(new UseAbilityCommand(unit, ability, c)) is var result
            && (result.IsValid || (result.Reason == ValidationReason.SecondTargetMissing && affordable))).ToList();
        return new TargetingArea(visible, blocked, valid);
    }

    /// <summary>
    /// A two-target spell (Conduit Line; Rulebook §14) after its first target <paramref name="first"/>: the range
    /// cells again, and the second targets that would be accepted now.
    /// </summary>
    public TargetingArea GetSecondTargetingArea(UnitId unit, AbilityId ability, GridPos first)
    {
        var area = GetTargetingArea(unit, ability);
        var cells = area.VisibleCells.Concat(area.BlockedCells);
        var user = _state.GetUnit(unit);
        if (RequireAbility(user, ability).Spell is { } spell && SpellMoves.PicksDestination(spell))
        {
            // Arc Step (Rulebook §14): the landings beside the first target, not the spell's range
            cells = _state.UnitAt(first) is { } carried ? SpellMoves.Destinations(_state, user, spell, carried) : [];
            var destinations = cells.Where(c => Validate(new UseAbilityCommand(unit, ability, first, c)).IsValid).ToList();
            return new TargetingArea(destinations, [], destinations);
        }

        var valid = cells.Where(c => Validate(new UseAbilityCommand(unit, ability, first, c)).IsValid).ToList();
        return area with { ValidTargets = valid };
    }

    /// <summary>
    /// The jumps an Arc Discharge spell (Rulebook §14) would make if <paramref name="unit"/>'s cast hit the unit on
    /// <paramref name="target"/> now (first jump first); empty for other spells or an empty cell.
    /// </summary>
    public IReadOnlyList<(UnitId From, UnitId To)> PreviewChain(UnitId unit, AbilityId ability, GridPos target)
    {
        var spell = RequireAbility(_state.GetUnit(unit), ability).Spell;
        return spell is null || _state.UnitAt(target) is not { } first
            ? []
            : Lightning.ChainPath(_state, spell, _state.GetUnit(unit), first).Select(j => (j.From.Id, j.To.Id)).ToList();
    }

    /// <summary>Conduit Line's cells (Rulebook §14): the line between two targets' cells, both included.</summary>
    public static IReadOnlyList<GridPos> GetConduitLineCells(GridPos first, GridPos second) => Lightning.ConduitLineCells(first, second);

    /// <summary>
    /// The units an area spell (Rulebook §4.7) would resolve if <paramref name="unit"/> cast it at
    /// <paramref name="target"/> now, each with its odds (Rulebook §2.2, §2.4), and the damage range; no units for a
    /// spell without an area.
    /// </summary>
    public AreaPreview PreviewArea(UnitId unit, AbilityId ability, GridPos target)
    {
        var user = _state.GetUnit(unit);
        var definition = RequireAbility(user, ability);
        var spell = definition.Spell;
        var units = GetAreaCells(unit, ability, target)
            .Select(_state.UnitAt)
            .OfType<Unit>()
            .Distinct()
            .Where(u => spell?.SparesCaster != true || u.Id != user.Id)
            .Where(u => spell?.EnemiesOnly != true || u.Faction != user.Faction)
            .Where(u => spell?.AlliesOnly != true || u.Faction == user.Faction)
            .Select(u =>
            {
                var (hit, graze) = Odds(_state.Rules, user, u, definition, inArea: true);
                return new AreaPreviewUnit(u.Id, SpellExecutor.Rolls(user, u, definition, inArea: true), hit, graze);
            })
            .ToList();
        var damage = DamageDice(user, definition, _state.Rules);
        return new AreaPreview(
            units,
            damage is { } min ? AttackResolver.MinDamage(min, user.DamageBonus, _state.Rules) : 0,
            damage is { } max ? AttackResolver.MaxDamage(max, user.DamageBonus, _state.Rules) : 0);
    }

    /// <summary>Validity, LOS, hit chance, damage range and (spells) cost for using an ability on <paramref name="target"/>.</summary>
    public AbilityPreview PreviewAbility(UnitId unit, AbilityId ability, GridPos target, GridPos? second = null)
    {
        var user = _state.GetUnit(unit);
        var definition = RequireAbility(user, ability);
        var validation = Validate(new UseAbilityCommand(unit, ability, target, second));
        var hasLos = _state.Map.Contains(target)
            && (Warp.Curves(_state, user, definition)
                || LineOfSight.HasLineOfSight(_state.MapFor(definition.Delivery), user.Position, target));
        var targetUnit = _state.UnitAt(target);
        var (hitChance, grazeChance) = targetUnit is null
            ? (0, 0)
            : Odds(_state.Rules, user, targetUnit, definition, inArea: definition.Spell?.Area is not null, _state);
        var damage = DamageDice(user, definition, _state.Rules);
        var extra = user.Inventory.AmmunitionFor(definition.Ammunition)?.BonusDamage ?? MomentumDice(user, definition);
        var rules = _state.Rules;
        var bonus = user.DamageBonus;
        return new AbilityPreview(
            validation.IsValid,
            validation.Reason,
            hasLos,
            hitChance,
            grazeChance,
            damage is { } min ? AttackResolver.MinDamage(min, bonus, rules, extra) : 0,
            damage is { } max ? AttackResolver.MaxDamage(max, bonus, rules, extra) : 0,
            PreviewCost(unit, ability));
    }

    /// <summary>
    /// The chances (0..1) that <paramref name="user"/>'s <paramref name="definition"/> Hits (or Crits) and Grazes
    /// <paramref name="target"/> now (Rulebook §2.2, §2.4): (1, 0) when it isn't rolled against (objects, willing targets,
    /// no-roll spells). Shared by the previews and the AI. With <paramref name="state"/>, the Warp Fields count too
    /// (Rulebook §11).
    /// </summary>
    internal static (double Hit, double Graze) Odds(
        RulesConfig rules, Unit user, Unit target, AbilityDefinition definition, bool inArea,
        IReadOnlyBattleState? state = null)
    {
        var rolls = definition.IsSpell ? SpellExecutor.Rolls(user, target, definition, inArea) : !target.IsObject;
        if (!rolls)
        {
            return (1, 0);
        }

        var bonusToHit = user.AttackBonusFor(definition) + ConditionRules.AttackRollBonus(user.Conditions)
            + ConditionRules.IncomingAttackBonus(target.Conditions, definition.Delivery)
            + (state is null ? 0 : Warp.ShotBonus(state, user, target.Position, definition));
        var downgraded = definition.DealsDamage
            && ConditionRules.DowngradesAttack(user.Conditions, definition.DamageType == DamageType.Physical);
        var defense = target.CurrentDefense();
        return (AttackResolver.HitChance(bonusToHit, defense, rules, downgraded),
            AttackResolver.GrazeChance(bonusToHit, defense, rules, downgraded));
    }

    /// <summary>For a spell, what its energy cost would take from the unit now (or why it can't); null otherwise.</summary>
    public CostPlan? PreviewCost(UnitId unit, AbilityId ability) => PreviewCost(unit, ability, []);

    /// <summary>
    /// The same with the cells the caster picked so far (<paramref name="chosen"/>): a Draw takes the picked Charged units
    /// first, then the suggested ones (Rulebook §9.7).
    /// </summary>
    public CostPlan? PreviewCost(UnitId unit, AbilityId ability, IReadOnlyList<GridPos> chosen)
    {
        var user = _state.GetUnit(unit);
        return RequireAbility(user, ability).Spell?.Cost.Plan(user, _state, chosen);
    }

    /// <summary>Checks a command without changing anything.</summary>
    public ValidationResult Validate(ICommand command) => _validator.Validate(command);

    /// <summary>
    /// Validates then executes: rejected commands change nothing and spend nothing. An accepted command may stop at a
    /// reaction (<see cref="CommandResult.Pending"/>); answer it with a <see cref="ReactCommand"/>, which returns the
    /// events that follow.
    /// </summary>
    public CommandResult Execute(ICommand command)
    {
        var validation = _validator.Validate(command);
        if (!validation.IsValid)
        {
            return CommandResult.Rejected(validation.Reason);
        }

        var (events, pending) = _executor.Execute(command);
        return CommandResult.Accepted(events, pending);
    }

    private static AbilityDefinition RequireAbility(Unit unit, AbilityId ability) =>
        unit.FindAbility(ability)
        ?? throw new ArgumentException($"Unit '{unit.Id}' has no ability '{ability}'.", nameof(ability));

    /// <summary>
    /// The damage dice shown in previews: weapon damage, a spell's damage effect, Momentum Strike's melee weapon, Push's,
    /// Gravitic Pull's or a slide's collision dice, Gravity Well's or Drop's damage; null for spells that deal none.
    /// </summary>
    private static DiceExpression? DamageDice(Unit user, AbilityDefinition ability, RulesConfig rules) =>
        ability.Spell is not { } spell
        ? ability.Damage
        : spell.Effects.OfType<DamageEffect>().Select(e => (DiceExpression?)e.Damage).FirstOrDefault()
            ?? (spell.Effects.Any(e => e is MomentumStrikeEffect or DashEffect or WeaponStrikeEffect)
                ? OpportunityAttacks.MeleeWeaponAttack(user, rules)?.Damage
                : null)
            ?? spell.Effects.OfType<PushEffect>().Select(e => (DiceExpression?)e.CollisionDamage).FirstOrDefault()
            ?? spell.Effects.OfType<PullEffect>().Select(e => (DiceExpression?)e.CollisionDamage).FirstOrDefault()
            ?? spell.Effects.OfType<GravityWellEffect>().Select(e => (DiceExpression?)e.Damage).FirstOrDefault()
            ?? spell.Effects.OfType<SlideEffect>().Select(e => (DiceExpression?)e.CollisionDamage).FirstOrDefault()
            ?? spell.Effects.OfType<DropEffect>().Select(e => (DiceExpression?)e.Damage).FirstOrDefault();

    /// <summary>Momentum Strike's bonus dice if cast now (all kinetic spent); null for other abilities.</summary>
    private static DiceExpression? MomentumDice(Unit user, AbilityDefinition ability) =>
        ability.Spell?.Effects.OfType<MomentumStrikeEffect>().FirstOrDefault()?.BonusDice(user.Kinetic.Value);
}
