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
        AmmunitionDefinition? ammunition = null)
    {
        var spell = ability.Spell ?? throw new InvalidOperationException($"Spell '{ability.Id}' has no spell data.");
        var transfer = spell.Effects.OfType<ThermalTransferEffect>().Sum(t => t.TargetDelta(caster.Thermal.Value));
        var plan = spell.Cost.Plan(caster);
        if (!plan.IsAffordable)
        {
            throw new InvalidOperationException($"Validated spell '{ability.Id}' cost is unaffordable: {plan.Reason}.");
        }

        foreach (var change in plan.Changes)
        {
            StateOps.ChangePool(caster, change.Pool, change.Delta, ResourceChangeCause.Cost, events);
        }

        var walls = spell.Effects.OfType<WallEffect>().ToList();
        foreach (var wall in walls)
        {
            WallRaiser.Raise(state, caster, cell, wall, events);
        }

        var inArea = 0;
        if (spell.Area is { } area)
        {
            // MAGIC_SPEC §7.21: every living unit on the area's cells, each resolved like a single target
            var targets = area.Cells(state.Map, caster.Position, cell)
                .Select(state.UnitAt)
                .OfType<Unit>()
                .Distinct()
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
                };
                foreach (var pending in Resolve(each))
                {
                    yield return pending;
                }
            }

            StateOps.ResolveDefeats(state, targets, events);
        }
        else if (walls.Count == 0 && target is not null)
        {
            var cast = new CastContext(
                state, reactions, caster, target, ability, spell, ammunition, KineticSpent(plan), dice, events)
            {
                TransferDelta = transfer,
            };
            foreach (var pending in Resolve(cast))
            {
                yield return pending;
            }

            if (cast.Hit)
            {
                StateOps.ResolveDefeats(state, [target], events);
            }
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
            case ThermalEffect thermal:
                ThermalShock.Shift(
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
                StateOps.ApplyCondition(
                    state, target, state.Rules.Conditions.Get(condition.ConditionId), caster.ConditionTurnBonus,
                    cast.Events);
                break;
            default:
                throw new ArgumentException($"Unknown spell effect {effect.GetType().Name}.", nameof(effect));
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

        /// <summary>Thermal Transfer's shift on the target (the caster gets the inverse); 0 for other spells.</summary>
        public int TransferDelta { get; init; }

        public bool Critical { get; set; }

        public List<DiceExpression> ExtraDice { get; } = [];
    }
}
