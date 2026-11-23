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
/// thermal consequence (hit or miss; it may overload the caster), and finally resolves defeats.
/// </summary>
internal static class SpellExecutor
{
    /// <summary>
    /// Runs <paramref name="ability"/>'s spell from <paramref name="caster"/> at <paramref name="target"/> (the unit on
    /// <paramref name="cell"/>, if any; a wall spell raises its wall on <paramref name="cell"/>'s side instead);
    /// <paramref name="ammunition"/> is what the cast spent (Fling), whose bonus dice join each damage effect's roll.
    /// </summary>
    internal static void Cast(
        BattleState state,
        Unit caster,
        AbilityDefinition ability,
        GridPos cell,
        Unit? target,
        IDiceRoller dice,
        List<IBattleEvent> events,
        AmmunitionDefinition? ammunition = null)
    {
        var spell = ability.Spell ?? throw new InvalidOperationException($"Spell '{ability.Id}' has no spell data.");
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

        if (walls.Count == 0 && target is not null
            && Resolve(state, caster, target, ability, spell, ammunition?.BonusDamage, dice, events))
        {
            StateOps.ResolveDefeats(state, [target], events);
        }

        if (spell.CasterThermal != 0 && state.Phase != BattlePhase.Ended && caster.IsAlive)
        {
            ThermalShock.Shift(
                state, caster, spell.CasterThermal, ResourceChangeCause.Consequence, causer: null, dice, events);
            StateOps.ResolveDefeats(state, [caster], events);
        }
    }

    /// <summary>The roll (against an enemy) and the effects; false on a miss.</summary>
    private static bool Resolve(
        BattleState state,
        Unit caster,
        Unit target,
        AbilityDefinition ability,
        SpellDefinition spell,
        DiceExpression? extraDice,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        var critical = false;
        if (target.Faction != caster.Faction && !target.IsObject)
        {
            var armor = target.ArmorClassAgainst(ability.Delivery);
            var roll = RollEvents.Attack(caster, target, armor, dice, state.Rules, events);
            events.Add(new AttackRolled(
                caster.Id, target.Id, roll.NaturalRoll, roll.Total, armor, roll.Hit, roll.Critical, ability.Delivery));
            if (!roll.Hit)
            {
                return false;
            }

            critical = roll.Critical;
        }

        foreach (var effect in spell.Effects)
        {
            if (state.Phase == BattlePhase.Ended)
            {
                break;
            }

            Apply(state, caster, target, ability, effect, critical, extraDice, dice, events);
        }

        return true;
    }

    private static void Apply(
        BattleState state,
        Unit caster,
        Unit target,
        AbilityDefinition ability,
        SpellEffect effect,
        bool critical,
        DiceExpression? extraDice,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        switch (effect)
        {
            case DamageEffect damage:
                StateOps.Damage(
                    target,
                    Dealt(state, caster, ability, RollEvents.Damage(
                        caster, target, RollPurpose.Damage, damage.Damage, critical, extraDice, ability.DamageType,
                        dice, state.Rules, events)),
                    ability.DamageType,
                    events);
                break;
            case ThermalEffect thermal:
                ThermalShock.Shift(state, target, thermal.TargetDelta, ResourceChangeCause.Transfer, caster, dice, events);
                break;
            case WallEffect:
                break;
            case PushEffect push:
                PushResolver.Apply(state, caster, target, ability, push, critical, dice, events);
                break;
            default:
                throw new ArgumentException($"Unknown spell effect {effect.GetType().Name}.", nameof(effect));
        }
    }

    /// <summary>Damage after the caster's conditions for the spell's delivery (Overheated halves melee spells, …).</summary>
    internal static int Dealt(BattleState state, Unit caster, AbilityDefinition ability, int damage) =>
        Crpg.Core.Conditions.ConditionRules.ModifyDamageDealt(
            caster.Conditions, ability.Delivery, damage, state.Rules.MinimumDamageOnHit);
}
