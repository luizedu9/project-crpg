using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Executes a validated spell after <c>AbilityUsed</c> (PROJECT_SPEC §4.5): pays the energy cost, rolls a d20 vs Defense against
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
        Unit? second = null,
        IReadOnlyList<GridPos>? chosen = null)
    {
        // Rulebook §9.5: a spell's overloads resolve after all its thermal changes
        var owns = ThermalShock.Open(state);
        foreach (var pending in Resolve(
            state, reactions, caster, ability, cell, target, dice, events, ammunition, second, chosen ?? []))
        {
            yield return pending;
        }

        if (owns)
        {
            StateOps.ResolveDefeats(state, ThermalShock.Flush(state, dice, events), events);
        }
    }

    private static IEnumerable<PendingReaction> Resolve(
        BattleState state,
        Reactions reactions,
        Unit caster,
        AbilityDefinition ability,
        GridPos cell,
        Unit? target,
        IDiceRoller dice,
        List<IBattleEvent> events,
        AmmunitionDefinition? ammunition,
        Unit? second,
        IReadOnlyList<GridPos> chosen)
    {
        var spell = ability.Spell ?? throw new InvalidOperationException($"Spell '{ability.Id}' has no spell data.");
        var transfer = spell.Effects.OfType<ThermalTransferEffect>().Sum(t => t.TargetDelta(caster.Thermal.Value));
        var plan = spell.Cost.Plan(caster, state);
        if (!plan.IsAffordable)
        {
            throw new InvalidOperationException($"Validated spell '{ability.Id}' cost is unaffordable: {plan.Reason}.");
        }

        StateOps.PayCost(state, caster, plan, events); // Flow: the water leaves its sources first (Rulebook §4.9)

        var walls = spell.Effects.OfType<WallEffect>().ToList();
        foreach (var wall in walls)
        {
            WallRaiser.Raise(state, caster, cell, wall, events);
        }

        if (spell.Effects.Any(e => e is CondenseEffect))
        {
            Water.Add(state, [cell], GroundChangeCause.Condense, events); // Rulebook §13
        }

        var cellSpell = walls.Count > 0 || spell.Effects.Any(e => e is CondenseEffect or DrawWaterEffect);
        var landing = new List<GridPos> { cell }; // where the water the cost took lands (Rulebook §4.9)
        var direction = cell == caster.Position ? (0, 0) : GridDirection.Snap(caster.Position, cell);
        var inArea = 0;
        if (spell.Area is { } area)
        {
            var areaMap = state.MapFor(ability.Delivery); // melee areas (Endothermic Cone, Gust, Tidal Wave) ignore steam
            if (spell.Effects.Any(e => e is ClearSteamEffect))
            {
                ClearSteam(state, area.Cells(areaMap, caster.Position, cell), events);
            }

            // Rulebook §4.7: every living unit on the area's cells, each resolved like a single target; units that
            // slide go farthest first, so the ones in front don't block them (Rulebook §13)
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
                // an area of fire, whatever the rolls, ignites the oil in it and thaws its ice; only the chosen wet cells
                // boil (Rulebook §4.9, §12.3)
                TerrainEffects.HeatWithoutBoiling(state, areaCells, events);
                if (spell.Effects.OfType<ChosenBoilEffect>().Any())
                {
                    Water.Evaporate(state, chosen.Where(state.IsWet).ToList(), events);
                }
            }
        }
        else if (spell.SecondTarget && target is not null && second is not null)
        {
            var pair = spell.Effects.OfType<LodestoneEffect>().FirstOrDefault() is { } lodestone
                ? Lodestone(state, reactions, caster, target, second, ability, lodestone, dice, events)
                : ConduitLine(state, reactions, caster, target, second, ability, spell, ammunition, dice, events);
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

            transfer = AttackResolver.Reduce(transfer, cast.Outcome); // a graze moves half (Rulebook §2.2)
            var reached = new List<Unit> { target };
            if (cast.Hit && !cast.Graze && spell.Conductor is { } conductor && state.Phase != BattlePhase.Ended)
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

        // conservation (Rulebook §9): the caster gets the inverse of what it gives — hit or miss; an area pays per unit
        var consequence = spell.Area is null ? spell.CasterThermal - transfer : spell.CasterThermal * inArea;
        if (consequence != 0 && state.Phase != BattlePhase.Ended && caster.IsAlive)
        {
            ThermalShock.Shift(
                state, caster, consequence, ResourceChangeCause.Consequence, dice, events);
            StateOps.ResolveDefeats(state, [caster], events);
        }
    }

    /// <summary>
    /// Whether <paramref name="caster"/>'s spell rolls against <paramref name="target"/> (Rulebook §2.4): never against an
    /// object or for a no-roll spell; always against an enemy; against an ally (not the caster) caught in an area, or
    /// aimed at by a damaging spell — harmful effects roll against allies too. A spell aimed at oneself or an ally
    /// otherwise succeeds.
    /// </summary>
    internal static bool Rolls(Unit caster, Unit target, AbilityDefinition ability, bool inArea)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(ability);
        return !target.IsObject && ability.Attack != AttackAttribute.None
            && (target.Faction != caster.Faction
                || (target.Id != caster.Id
                    && (inArea || ability.Spell?.Effects.Any(e => e is DamageEffect) == true)));
    }

    /// <summary>
    /// The roll (<see cref="Rolls"/>, with its reactions) and the effects with its outcome; <c>Hit</c> stays false on a
    /// miss. Without a roll the effects apply in full.
    /// </summary>
    private static IEnumerable<PendingReaction> Resolve(CastContext cast)
    {
        var (caster, target) = (cast.Caster, cast.Target);
        var attack = new AttackResult();
        if (cast.Spell.Conductor is not null && target.Faction == caster.Faction)
        {
            yield break; // lightning conducts through the caster's side (Rulebook §14): no effects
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

        var rolled = Rolls(caster, target, cast.Ability, cast.IsArea);
        if (rolled)
        {
            var armor = target.DefenseAgainst(cast.Ability.Delivery);
            foreach (var pending in cast.Reactions.RollAttack(caster, target, cast.Ability, armor, attack, cast.Events))
            {
                yield return pending;
            }

            if (!attack.Roll.Landed)
            {
                yield break;
            }
        }
        else
        {
            Reactions.LoadShot(caster, cast.Ability, attack, cast.Events); // a Fling at an object still uses Thermal Tip
        }

        cast.Hit = true;
        cast.Outcome = rolled ? attack.Roll.Outcome : RollOutcome.Hit;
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

        cast.Reactions.ApplyOnHit(attack, target, cast.Events, cast.Outcome); // Thermal Tip on a Fling
        ShiftObjectByElement(cast);
    }

    /// <summary>
    /// A Fire or Ice spell that lists no thermal shift still moves an object's temperature by
    /// <see cref="MagicRules.ObjectElementShift"/> (+ for Fire, − for Ice; Cryo Barrier, Rulebook §12.4).
    /// </summary>
    private static void ShiftObjectByElement(CastContext cast)
    {
        var (target, ability) = (cast.Target, cast.Ability);
        if (!target.IsObject || !target.IsAlive || cast.State.Phase == BattlePhase.Ended
            || ability.DamageType is not (DamageType.Fire or DamageType.Ice)
            || cast.Spell.Effects.Any(e => e is ThermalEffect or ThermalTransferEffect))
        {
            return;
        }

        var shift = cast.State.Rules.Magic.ObjectElementShift;
        Water.ThermalHit(
            cast.State, target, ability.DamageType == DamageType.Fire ? shift : -shift, ResourceChangeCause.Transfer,
            cast.Dice, cast.Events);
    }

    private static IEnumerable<PendingReaction> Apply(CastContext cast, SpellEffect effect)
    {
        var (state, caster, target, ability) = (cast.State, cast.Caster, cast.Target, cast.Ability);
        switch (effect)
        {
            case DamageEffect damage:
                var dealt = RollEvents.Damage(
                    caster, target, RollPurpose.Damage, damage.Damage, cast.Outcome, cast.ExtraDice, 0,
                    ability.DamageType, cast.Dice, state.Rules, cast.Events);
                var melee = ability.Delivery == Delivery.Melee && !cast.IsArea; // an area isn't a melee blow
                foreach (var pending in cast.Reactions.TakeDamage(
                    caster, target, dealt, ability.DamageType, melee, cast.Events, meleeHit: melee, graze: cast.Graze))
                {
                    yield return pending;
                }

                break;
            case ThermalTransferEffect when cast.TransferDelta != 0:
                ThermalShock.Shift(
                    state, target, AttackResolver.Reduce(cast.TransferDelta, cast.Outcome), ResourceChangeCause.Transfer,
                    cast.Dice, cast.Events);
                break;
            case ThermalTransferEffect:
                break;
            case RemoveConditionEffect remove when !cast.Graze && target.HasCondition(remove.ConditionId):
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
                    yield return pending; // Quench (Rulebook §13) may cancel the heat
                }

                if (cast.Reactions.QuenchedLast is null)
                {
                    Water.ThermalHit(
                        state, target, AttackResolver.Reduce(thermal.TargetDelta, cast.Outcome),
                        ResourceChangeCause.Transfer, cast.Dice, cast.Events, heatsCell: !cast.IsArea);
                }

                break;
            case ThermalEffect thermal:
                Water.ThermalHit(
                    state, target, AttackResolver.Reduce(thermal.TargetDelta, cast.Outcome),
                    ResourceChangeCause.Transfer, cast.Dice, cast.Events);
                break;
            case WallEffect:
                break;
            case PushEffect push:
                foreach (var pending in PushResolver.Apply(
                    state, cast.Reactions, caster, target, ability, push, cast.Outcome, cast.Dice, cast.Events))
                {
                    yield return pending;
                }

                break;
            case SurgeEffect surge:
                caster.Resources = caster.Resources with { StrideBonus = caster.Resources.StrideBonus + surge.MovePoints };
                cast.Events.Add(new MovePointsGained(caster.Id, surge.MovePoints, caster.Resources.StrideBonus));
                break;
            case ApplyConditionEffect when cast.Graze:
                break; // a graze never applies a condition (Rulebook §2.2)
            case ApplyConditionEffect condition:
                var applied = state.Rules.Conditions.Get(condition.ConditionId);
                StateOps.ApplyCondition(state, target, applied, caster, cast.Events, aimed: !cast.IsArea);
                if (applied.Effects.Any(e => e is Conditions.ChargeAura))
                {
                    ChargeField.Pulse(state, target, cast.Events); // Magnetic Aura charges its reach at once
                }

                break;
            case LodestoneEffect:
            case ChosenBoilEffect:
            case ClearSteamEffect:
            case CondenseEffect:
            case DrawWaterEffect:
                break;
            case SlideEffect slide:
                foreach (var pending in PushResolver.SlideAndCollide(
                    state, cast.Reactions, caster, target, ability, cast.Direction, slide, cast.Outcome, cast.Dice,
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
    /// Gust (Rulebook §13): the steam on every cell of the area blows away before its units are resolved (the area
    /// is computed ignoring steam: wind isn't stopped by it).
    /// </summary>
    private static void ClearSteam(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        var cleared = cells.Where(state.RemoveSteam).ToList();

        if (cleared.Count > 0)
        {
            events.Add(new AreaEffectChanged(Terrain.AreaEffect.Steam, [], cleared.OrderBy(c => c.Y).ThenBy(c => c.X).ToList()));
            Water.UpdateBlind(state, events);
        }
    }

    /// <summary>
    /// Momentum Strike (Rulebook §10): the hit deals the caster's melee attack damage (its dice and type) + Might +
    /// the bonus dice for the kinetic spent (<see cref="MomentumStrikeEffect.BonusDice"/>; doubled on a Critical). No
    /// kinetic gain.
    /// </summary>
    private static IEnumerable<PendingReaction> MomentumStrike(CastContext cast, MomentumStrikeEffect momentum)
    {
        var (state, caster, target) = (cast.State, cast.Caster, cast.Target);
        var weapon = OpportunityAttacks.ReactionAttack(caster)
            ?? throw new InvalidOperationException($"Validated Momentum Strike of '{caster.Id}' has no melee attack.");
        var extra = cast.ExtraDice.ToList();
        if (momentum.BonusDice(cast.KineticSpent) is { } bonusDice)
        {
            extra.Add(bonusDice);
        }

        var rolled = RollEvents.Damage(
            caster, target, RollPurpose.Damage, weapon.Damage, cast.Outcome, extra, 0, weapon.DamageType,
            cast.Dice, state.Rules, cast.Events);
        var dealt = rolled;
        foreach (var pending in cast.Reactions.TakeDamage(
            caster, target, dealt, weapon.DamageType, absorbable: true, cast.Events, meleeHit: true, graze: cast.Graze))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Arc Discharge (Rulebook §14), after the first target was hit: the lightning follows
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
                    Outcome = first.Outcome,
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
    /// Conduit Line (Rulebook §14): lightning between the two targets — every living unit on the line between them (both
    /// included, row order) is resolved like an area unit (a roll per enemy; the caster's side conducts), then every unit
    /// on the line is grounded.
    /// </summary>
    private static IEnumerable<PendingReaction> ConduitLine(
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
        var units = Lightning.ConduitLineUnits(state, first.Position, second.Position);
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
    /// Lodestone (Rulebook §14): a roll against each enemy target (one that resists isn't pulled); each pulled target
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
                caster, unit, ability, unit.DefenseAgainst(ability.Delivery), attack, events))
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
            moved |= PushResolver.Slide(state, unit, dx, dy, lodestone.Cells, dice, events).CellsMoved > 0;
        }

        if (!moved || Octagonal.Distance(first.Position, second.Position) > 1)
        {
            yield break;
        }

        var damage = RollEvents.Damage(
            caster, pulled[0], RollPurpose.CollisionDamage, lodestone.CollisionDamage, RollOutcome.Hit, extraDice: null,
            ability.DamageType, dice, state.Rules, events);
        foreach (var unit in pulled.Where(u => u.IsAlive))
        {
            foreach (var pending in reactions.TakeDamage(caster, unit, damage, DamageType.Physical, true, events))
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

        /// <summary>One unit of an area spell: its damage is never a melee hit (no Absorb Impact, no Cryo Snap).</summary>
        public bool IsArea { get; init; }

        /// <summary>The spell's direction (caster → clicked cell, snapped to the 8 directions): where slides go.</summary>
        public (int Dx, int Dy) Direction { get; init; }

        /// <summary>Thermal Transfer's shift on the target (the caster gets the inverse); 0 for other spells.</summary>
        public int TransferDelta { get; init; }

        /// <summary>An Arc Discharge jump (Rulebook §14): no roll of its own; it takes the first target's result.</summary>
        public bool Jumped { get; init; }

        /// <summary>The outcome the effects apply with (a Critical doubles dice, a Graze reduces them, Rulebook §2.2).</summary>
        public RollOutcome Outcome { get; set; } = RollOutcome.Hit;

        public bool Graze => Outcome == RollOutcome.Graze;

        public List<DiceExpression> ExtraDice { get; } = [];
    }
}
