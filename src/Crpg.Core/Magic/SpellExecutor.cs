using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Executes a validated spell after <c>AbilityUsed</c> (MAGIC_SPEC §5): pays the energy cost, rolls a d20 vs AC against
/// an enemy target (a miss skips the effects), applies the effects in order until the battle ends, then the caster's
/// thermal consequence (hit or miss; it may overload the caster), and finally resolves defeats. It is an iterator: it
/// yields when a reaction must be answered (<see cref="Reactions"/>).
/// </summary>
internal static class SpellExecutor
{
    /// <summary>
    /// Runs <paramref name="ability"/>'s spell from <paramref name="caster"/> at <paramref name="target"/> (the unit on
    /// <paramref name="cell"/>, if any; a wall spell raises its wall on <paramref name="cell"/>'s side instead);
    /// <paramref name="ammunition"/> is what the cast spent (Fling), whose bonus dice join each damage effect's roll.
    /// </summary>
    internal static IEnumerable<PendingReaction> Cast(
        BattleState state,
        Reactions reactions,
        Unit caster,
        AbilityDefinition ability,
        GridPos cell,
        Unit? target,
        IDiceRoller dice,
        List<IBattleEvent> events,
        AmmunitionDefinition? ammunition = null,
        Unit? second = null)
    {
        var spell = ability.Spell ?? throw new InvalidOperationException($"Spell '{ability.Id}' has no spell data.");
        var transfer = spell.Effects.OfType<ThermalTransferEffect>().Sum(t => t.TargetDelta(caster.Thermal.Value));
        var plan = spell.Cost.Plan(caster, state);
        if (!plan.IsAffordable)
        {
            throw new InvalidOperationException($"Validated spell '{ability.Id}' cost is unaffordable: {plan.Reason}.");
        }

        Water.Take(state, plan.WaterCells, events); // Flow: the water leaves its sources first (MAGIC_SPEC §7.29)
        foreach (var change in plan.Changes)
        {
            StateOps.ChangePool(caster, change.Pool, change.Delta, ResourceChangeCause.Cost, events);
        }

        var walls = spell.Effects.OfType<WallEffect>().ToList();
        foreach (var wall in walls)
        {
            WallRaiser.Raise(state, caster, cell, wall, events);
        }

        if (spell.Effects.Any(e => e is CondenseEffect))
        {
            Water.Add(state, [cell], WaterChangeCause.Condense, events); // MAGIC_SPEC §7.30
        }

        var cellSpell = walls.Count > 0 || spell.Effects.Any(e => e is CondenseEffect or DrawWaterEffect);
        var landing = new List<GridPos> { cell }; // where the water the cost took lands (MAGIC_SPEC §7.29)
        var direction = cell == caster.Position ? (0, 0) : GridDirection.Snap(caster.Position, cell);
        var inArea = 0;
        if (spell.Area is { } area)
        {
            var areaMap = state.MapFor(ability.Delivery); // melee areas (Cone of Cold, Gust, Wave) ignore steam
            if (spell.Effects.Any(e => e is ClearSteamEffect))
            {
                ClearSteam(state, area.Cells(areaMap, caster.Position, cell), events);
            }

            // MAGIC_SPEC §7.21: every living unit on the area's cells, each resolved like a single target; units that
            // slide go farthest first, so the ones in front don't block them (MAGIC_SPEC §7.30)
            var areaCells = area.Cells(state.MapFor(ability.Delivery), caster.Position, cell);
            if (area is LineArea && areaCells.Count > 0)
            {
                landing = areaCells.Reverse().ToList(); // a wave carries its water to the far end
            }

            var slides = spell.Effects.Any(e => e is SlideEffect);
            var targets = areaCells
                .Select(state.UnitAt)
                .OfType<Unit>()
                .Distinct()
                .OrderByDescending(u => slides ? Octagonal.Distance(caster.Position, u.Position) : 0)
                .ToList();
            inArea = targets.Count;
            foreach (var hit in targets)
            {
                if (state.Phase == BattlePhase.Ended)
                {
                    break;
                }

                if (!hit.IsAlive)
                {
                    continue;
                }

                var each = new CastContext(
                    state, reactions, caster, hit, ability, spell, ammunition, KineticSpent(plan), dice, events)
                {
                    IsArea = true,
                    Direction = direction,
                };
                foreach (var pending in Resolve(each))
                {
                    yield return pending;
                }
            }

            StateOps.ResolveDefeats(state, targets, events);
            if (spell.Effects.OfType<ThermalEffect>().Any(t => t.TargetDelta > 0) && state.Phase != BattlePhase.Ended)
            {
                // an area of fire boils off every wet cell in it, empty or not (MAGIC_SPEC §7.29)
                Water.Evaporate(state, areaCells, events);
            }
        }
        else if (spell.SecondTarget && target is not null && second is not null)
        {
            var pair = spell.Effects.OfType<LodestoneEffect>().FirstOrDefault() is { } lodestone
                ? Lodestone(state, reactions, caster, target, second, ability, lodestone, dice, events)
                : Arc(state, reactions, caster, target, second, ability, spell, ammunition, dice, events);
            foreach (var pending in pair)
            {
                yield return pending;
            }
        }
        else if (!cellSpell && target is not null)
        {
            var cast = new CastContext(
                state, reactions, caster, target, ability, spell, ammunition, KineticSpent(plan), dice, events)
            {
                TransferDelta = transfer,
                Direction = direction,
            };
            foreach (var pending in Resolve(cast))
            {
                yield return pending;
            }

            var reached = new List<Unit> { target };
            if (cast.Hit && spell.Conductor is { } conductor && state.Phase != BattlePhase.Ended)
            {
                Ground(target, conductor, events);
                foreach (var pending in Chain(cast, conductor, reached))
                {
                    yield return pending;
                }
            }

            if (cast.Hit)
            {
                StateOps.ResolveDefeats(state, reached, events);
            }
        }

        if (plan.WaterCells.Count > 0 && state.Phase != BattlePhase.Ended)
        {
            Water.Land(state, landing, plan.WaterCells.Count, events); // hit or miss: the water flies
        }

        // conservation (MAGIC_SPEC §1): the caster gets the inverse of what it gives — hit or miss; an area pays per unit
        var consequence = spell.Area is null ? spell.CasterThermal - transfer : spell.CasterThermal * inArea;
        if (consequence != 0 && state.Phase != BattlePhase.Ended && caster.IsAlive)
        {
            ThermalShock.Shift(
                state, caster, consequence, ResourceChangeCause.Consequence, causer: null, dice, events);
            StateOps.ResolveDefeats(state, [caster], events);
        }
    }

    /// <summary>The roll (against an enemy, with its reactions) and the effects; <c>Hit</c> stays false on a miss.</summary>
    private static IEnumerable<PendingReaction> Resolve(CastContext cast)
    {
        var (caster, target) = (cast.Caster, cast.Target);
        var attack = new AttackResult();
        if (cast.Spell.Conductor is not null && target.Faction == caster.Faction)
        {
            yield break; // lightning conducts through the caster's side (MAGIC_SPEC §7.23): no effects
        }

        if (cast.Jumped)
        {
            cast.Hit = true; // a chain jump takes the first target's roll
            foreach (var effect in cast.Spell.Effects)
            {
                if (cast.State.Phase == BattlePhase.Ended)
                {
                    break;
                }

                foreach (var pending in Apply(cast, effect))
                {
                    yield return pending;
                }
            }

            yield break;
        }

        if (target.Faction != caster.Faction && !target.IsObject)
        {
            var armor = target.ArmorClassAgainst(cast.Ability.Delivery);
            foreach (var pending in cast.Reactions.RollAttack(caster, target, cast.Ability, armor, attack, cast.Events))
            {
                yield return pending;
            }

            if (!attack.Roll.Hit)
            {
                yield break;
            }
        }

        cast.Hit = true;
        cast.Critical = attack.Roll.Critical;
        if (cast.Ammunition?.BonusDamage is { } shot)
        {
            cast.ExtraDice.Add(shot);
        }

        cast.ExtraDice.AddRange(attack.ExtraDice);
        foreach (var effect in cast.Spell.Effects)
        {
            if (cast.State.Phase == BattlePhase.Ended)
            {
                break;
            }

            foreach (var pending in Apply(cast, effect))
            {
                yield return pending;
            }
        }

        cast.Reactions.ApplyOnHit(attack, target, cast.Events); // Heat Arrows on a Fling
    }

    private static IEnumerable<PendingReaction> Apply(CastContext cast, SpellEffect effect)
    {
        var (state, caster, target, ability) = (cast.State, cast.Caster, cast.Target, cast.Ability);
        switch (effect)
        {
            case DamageEffect damage:
                var dealt = Dealt(state, caster, ability, RollEvents.Damage(
                    caster, target, RollPurpose.Damage, damage.Damage, cast.Critical, cast.ExtraDice, 0,
                    ability.DamageType, cast.Dice, state.Rules, cast.Events));
                var melee = ability.Delivery == Delivery.Melee && !cast.IsArea; // an area isn't a melee blow
                foreach (var pending in cast.Reactions.TakeDamage(
                    caster, target, dealt, ability.DamageType, melee, cast.Events, meleeHit: melee))
                {
                    yield return pending;
                }

                break;
            case ThermalTransferEffect when cast.TransferDelta != 0:
                ThermalShock.Shift(
                    state, target, cast.TransferDelta, ResourceChangeCause.Transfer, caster, cast.Dice, cast.Events);
                break;
            case ThermalTransferEffect:
                break;
            case RemoveConditionEffect remove when target.HasCondition(remove.ConditionId):
                var ended = target.Conditions.First(c => c.Definition.Id == remove.ConditionId).Definition;
                target.RemoveCondition(remove.ConditionId);
                cast.Events.Add(new ConditionRemoved(target.Id, ended.Id, ended.Name));
                break;
            case RemoveConditionEffect:
                break;
            case HealingEffect heal:
                var healed = RollEvents.Roll(caster.Id, RollPurpose.Healing, heal.Amount, cast.Dice, cast.Events)
                    + caster.DamageBonus;
                var hpAfter = Math.Min(target.MaxHp, target.Hp + Math.Max(0, healed));
                cast.Events.Add(new UnitHealed(target.Id, hpAfter - target.Hp, hpAfter));
                target.Hp = hpAfter;
                break;
            case MomentumStrikeEffect momentum:
                foreach (var pending in MomentumStrike(cast, momentum))
                {
                    yield return pending;
                }

                break;
            case ThermalEffect thermal when thermal.TargetDelta > 0 && !target.IsObject:
                foreach (var pending in cast.Reactions.OfferQuench(caster, target, cast.Events))
                {
                    yield return pending; // Quench (MAGIC_SPEC §7.31) may cancel the heat
                }

                if (!cast.Reactions.Answer || cast.Reactions.QuenchedLast is null)
                {
                    Water.ThermalHit(
                        state, target, thermal.TargetDelta, ResourceChangeCause.Transfer, caster, cast.Dice, cast.Events);
                }

                break;
            case ThermalEffect thermal:
                Water.ThermalHit(
                    state, target, thermal.TargetDelta, ResourceChangeCause.Transfer, caster, cast.Dice, cast.Events);
                break;
            case WallEffect:
                break;
            case PushEffect push:
                foreach (var pending in PushResolver.Apply(
                    state, cast.Reactions, caster, target, ability, push, cast.Critical, cast.Dice, cast.Events))
                {
                    yield return pending;
                }

                break;
            case HasteEffect haste:
                caster.Resources = caster.Resources with
                {
                    MovePoints = caster.Resources.MovePoints + haste.MovePoints,
                    SpellMovePoints = caster.Resources.SpellMovePoints + haste.MovePoints,
                };
                cast.Events.Add(new MovePointsGained(caster.Id, haste.MovePoints, caster.Resources.MovePoints));
                break;
            case ApplyConditionEffect condition:
                var applied = state.Rules.Conditions.Get(condition.ConditionId);
                StateOps.ApplyCondition(state, target, applied, caster.ConditionTurnBonus, cast.Events);
                if (applied.Effects.Any(e => e is Conditions.ChargeAura))
                {
                    ChargeField.Pulse(state, target, cast.Events); // Magnetic Aura charges its reach at once
                }

                break;
            case LodestoneEffect:
            case ClearSteamEffect:
            case CondenseEffect:
            case DrawWaterEffect:
                break;
            case SlideEffect slide:
                foreach (var pending in PushResolver.SlideAndCollide(
                    state, cast.Reactions, caster, target, ability, cast.Direction, slide, cast.Critical, cast.Dice,
                    cast.Events))
                {
                    yield return pending;
                }

                break;
            default:
                throw new ArgumentException($"Unknown spell effect {effect.GetType().Name}.", nameof(effect));
        }
    }

    /// <summary>
    /// Gust (MAGIC_SPEC §7.30): the steam on every cell of the area blows away before its units are resolved (the area
    /// is computed ignoring steam: wind isn't stopped by it).
    /// </summary>
    private static void ClearSteam(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        var cleared = cells.Where(state.RemoveSteam).ToList();

        if (cleared.Count > 0)
        {
            events.Add(new SteamChanged([], cleared.OrderBy(c => c.Y).ThenBy(c => c.X).ToList()));
            Water.UpdateBlind(state, events);
        }
    }

    /// <summary>
    /// Momentum Strike (MAGIC_SPEC §7.8): the hit deals the caster's melee attack damage (its dice and type) + Might +
    /// 1 per <see cref="MomentumStrikeEffect.KineticPerDamage"/> kinetic spent (flat, never doubled). No kinetic gain.
    /// </summary>
    private static IEnumerable<PendingReaction> MomentumStrike(CastContext cast, MomentumStrikeEffect momentum)
    {
        var (state, caster, target) = (cast.State, cast.Caster, cast.Target);
        var weapon = OpportunityAttacks.ReactionAttack(caster)
            ?? throw new InvalidOperationException($"Validated Momentum Strike of '{caster.Id}' has no melee attack.");
        var bonus = MomentumBonus(cast.KineticSpent, momentum);
        var rolled = RollEvents.Damage(
            caster, target, RollPurpose.Damage, weapon.Damage, cast.Critical, cast.ExtraDice, bonus, weapon.DamageType,
            cast.Dice, state.Rules, cast.Events);
        var dealt = Dealt(state, caster, cast.Ability, rolled);
        foreach (var pending in cast.Reactions.TakeDamage(
            caster, target, dealt, weapon.DamageType, absorbable: true, cast.Events, meleeHit: true))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Chain lightning (MAGIC_SPEC §7.26), after the first target was hit: the lightning follows
    /// <see cref="Lightning.ChainPath"/>. An enemy takes the spell's effects with the first roll (a critical stays
    /// critical); the caster's side conducts. Every unit reached is grounded and added to <paramref name="reached"/>.
    /// </summary>
    private static IEnumerable<PendingReaction> Chain(CastContext first, string conductor, List<Unit> reached)
    {
        foreach (var (from, to) in Lightning.ChainPath(first.State, first.Spell, first.Target))
        {
            if (first.State.Phase == BattlePhase.Ended)
            {
                yield break;
            }

            reached.Add(to);
            var conducted = to.Faction == first.Caster.Faction;
            first.Events.Add(new LightningJumped(from.Id, to.Id, conducted));
            if (!conducted && to.IsAlive)
            {
                var hit = new CastContext(
                    first.State, first.Reactions, first.Caster, to, first.Ability, first.Spell, first.Ammunition,
                    first.KineticSpent, first.Dice, first.Events)
                {
                    IsArea = true,
                    Jumped = true,
                    Critical = first.Critical,
                };
                foreach (var pending in Resolve(hit))
                {
                    yield return pending;
                }
            }

            Ground(to, conductor, first.Events);
        }
    }

    /// <summary>
    /// Arc (MAGIC_SPEC §7.27): lightning between the two targets — every living unit on the line between them (both
    /// included, row order) is resolved like an area unit (a roll per enemy; the caster's side conducts), then every unit
    /// on the line is grounded.
    /// </summary>
    private static IEnumerable<PendingReaction> Arc(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit first,
        Unit second,
        AbilityDefinition ability,
        SpellDefinition spell,
        AmmunitionDefinition? ammunition,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        var units = Lightning.ArcUnits(state, first.Position, second.Position);
        foreach (var unit in units)
        {
            if (state.Phase == BattlePhase.Ended)
            {
                break;
            }

            var each = new CastContext(state, reactions, caster, unit, ability, spell, ammunition, 0, dice, events)
            {
                IsArea = true,
            };
            foreach (var pending in Resolve(each))
            {
                yield return pending;
            }
        }

        if (spell.Conductor is { } conductor)
        {
            foreach (var unit in units.Where(u => u.IsAlive))
            {
                Ground(unit, conductor, events);
            }
        }

        StateOps.ResolveDefeats(state, units, events);
    }

    /// <summary>
    /// Lodestone (MAGIC_SPEC §7.28): a roll against each enemy target (one that resists isn't pulled); each pulled target
    /// slides toward the other, the first target first, up to <see cref="LodestoneEffect.Cells"/> (stopping before
    /// anything in the way). If they end next to each other and one moved, one collision roll + the caster's Might hits
    /// each pulled target.
    /// </summary>
    private static IEnumerable<PendingReaction> Lodestone(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit first,
        Unit second,
        AbilityDefinition ability,
        LodestoneEffect lodestone,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        var pulled = new List<Unit>();
        foreach (var unit in new[] { first, second })
        {
            if (unit.Faction == caster.Faction)
            {
                pulled.Add(unit);
                continue;
            }

            var attack = new AttackResult();
            foreach (var pending in reactions.RollAttack(
                caster, unit, ability, unit.ArmorClassAgainst(ability.Delivery), attack, events))
            {
                yield return pending;
            }

            if (attack.Roll.Hit)
            {
                pulled.Add(unit);
            }
        }

        if (state.Phase == BattlePhase.Ended || !caster.IsAlive)
        {
            yield break;
        }

        var moved = false;
        foreach (var unit in pulled)
        {
            var other = unit == first ? second : first;
            if (!unit.IsAlive || Octagonal.Distance(unit.Position, other.Position) <= 1)
            {
                continue;
            }

            var (dx, dy) = GridDirection.Snap(unit.Position, other.Position);
            moved |= PushResolver.Slide(state, unit, dx, dy, lodestone.Cells, events).CellsMoved > 0;
        }

        if (!moved || Octagonal.Distance(first.Position, second.Position) > 1)
        {
            yield break;
        }

        var damage = Dealt(state, caster, ability, RollEvents.Damage(
            caster, pulled[0], RollPurpose.CollisionDamage, lodestone.CollisionDamage, critical: false, extraDice: null,
            ability.DamageType, dice, state.Rules, events));
        foreach (var unit in pulled.Where(u => u.IsAlive))
        {
            foreach (var pending in reactions.TakeDamage(caster, unit, damage, DamageType.Untyped, true, events))
            {
                yield return pending;
            }
        }

        StateOps.ResolveDefeats(state, pulled, events);
    }

    /// <summary>Lightning grounds <paramref name="unit"/>: it loses <paramref name="conductor"/> (<c>ConditionRemoved</c>).</summary>
    private static void Ground(Unit unit, string conductor, List<IBattleEvent> events)
    {
        if (unit.Conditions.FirstOrDefault(c => c.Definition.Id == conductor) is not { } charge)
        {
            return;
        }

        unit.RemoveCondition(conductor);
        events.Add(new ConditionRemoved(unit.Id, charge.Definition.Id, charge.Definition.Name));
    }

    /// <summary>Momentum Strike's flat damage for <paramref name="kinetic"/> spent: one per full step (7 kinetic at 2 → +3).</summary>
    internal static int MomentumBonus(int kinetic, MomentumStrikeEffect momentum) =>
        kinetic / Math.Max(1, momentum.KineticPerDamage);

    /// <summary>Damage after the caster's conditions for the spell's delivery (Overheated halves melee spells, …).</summary>
    internal static int Dealt(BattleState state, Unit caster, AbilityDefinition ability, int damage) =>
        Crpg.Core.Conditions.ConditionRules.ModifyDamageDealt(
            caster.Conditions, ability.Delivery, damage, state.Rules.MinimumDamageOnHit);

    private static int KineticSpent(CostPlan plan) =>
        -plan.Changes.Where(c => c.Pool == PoolKind.Kinetic).Sum(c => c.Delta);

    /// <summary>One cast's inputs and running result, shared by the resolution steps.</summary>
    private sealed class CastContext(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit target,
        AbilityDefinition ability,
        SpellDefinition spell,
        AmmunitionDefinition? ammunition,
        int kineticSpent,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        public BattleState State { get; } = state;

        public Reactions Reactions { get; } = reactions;

        public Unit Caster { get; } = caster;

        public Unit Target { get; } = target;

        public AbilityDefinition Ability { get; } = ability;

        public SpellDefinition Spell { get; } = spell;

        public AmmunitionDefinition? Ammunition { get; } = ammunition;

        public int KineticSpent { get; } = kineticSpent;

        public IDiceRoller Dice { get; } = dice;

        public List<IBattleEvent> Events { get; } = events;

        public bool Hit { get; set; }

        /// <summary>One unit of an area spell: its damage is never a melee hit (no Absorb Impact, no Cold Snap).</summary>
        public bool IsArea { get; init; }

        /// <summary>The spell's direction (caster → clicked cell, snapped to the 8 directions): where slides go.</summary>
        public (int Dx, int Dy) Direction { get; init; }

        /// <summary>Thermal Transfer's shift on the target (the caster gets the inverse); 0 for other spells.</summary>
        public int TransferDelta { get; init; }

        /// <summary>A chain lightning jump (MAGIC_SPEC §7.26): no roll of its own; it takes the first target's result.</summary>
        public bool Jumped { get; init; }

        public bool Critical { get; set; }

        public List<DiceExpression> ExtraDice { get; } = [];
    }
}
