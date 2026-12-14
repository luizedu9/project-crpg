using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Capacitor (Rulebook §14): charge drawn and stored on the caster, spent by the next Electric damage it deals — a spell
/// cast, Jolt, or a Ball Lightning strike — for extra dice.
/// </summary>
public static class Capacitor
{
    /// <summary>
    /// Whether <paramref name="ability"/> spends a Capacitor when cast: a spell dealing Electric damage on the cast
    /// (Spark, Arc Discharge, Grid Collapse, Tempest…). Jolt and Ball Lightning's strikes spend it when they deal theirs.
    /// </summary>
    public static bool Spends(AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        return ability.DamageType == DamageType.Electric && ability.Spell?.Effects.Any(e => e is DamageEffect) == true;
    }

    /// <summary>The extra dice of <paramref name="caster"/>'s Capacitor for <paramref name="ability"/>; null when none (<see cref="Spends"/>).</summary>
    public static DiceExpression? Bonus(Unit caster, AbilityDefinition ability) => Spends(ability) ? Held(caster) : null;

    /// <summary>
    /// The extra dice <paramref name="caster"/>'s Capacitor holds: its <see cref="StoredCharge.PerStack"/> once per stack
    /// (with the giver's dice steps); null when it holds none.
    /// </summary>
    public static DiceExpression? Held(Unit caster)
    {
        ArgumentNullException.ThrowIfNull(caster);
        foreach (var held in caster.Conditions)
        {
            if (caster.SteppedEffects(held).OfType<StoredCharge>().FirstOrDefault() is { } stored)
            {
                var dice = stored.PerStack;
                return new DiceExpression(dice.Count * held.Stacks, dice.Sides, dice.Bonus * held.Stacks);
            }
        }

        return null;
    }

    /// <summary>
    /// Capacitor is cast: the cost already took each charge of <paramref name="drawn"/> (not grounding); now
    /// <paramref name="caster"/> gains its condition once per charge, each a stack up to the condition's
    /// <see cref="ConditionDefinition.MaxStacks"/>.
    /// </summary>
    internal static void Store(
        BattleState state,
        Unit caster,
        CapacitorEffect effect,
        IReadOnlyList<(UnitId Unit, string ConditionId)> drawn,
        List<IBattleEvent> events)
    {
        var condition = state.Rules.Conditions.Get(effect.ConditionId);
        for (var i = 0; i < drawn.Count; i++)
        {
            StateOps.ApplyCondition(state, caster, condition, caster, events);
        }
    }

    /// <summary>
    /// <paramref name="caster"/>'s stored charge is spent (an Electric damage it dealt, hit or miss): its Capacitor ends.
    /// </summary>
    internal static void Discharge(BattleState state, Unit caster, List<IBattleEvent> events)
    {
        if (state.Phase == BattlePhase.Ended)
        {
            return;
        }

        foreach (var held in caster.Conditions.Where(c => c.Definition.Effects.Any(e => e is StoredCharge)).ToList())
        {
            caster.RemoveCondition(held.Definition.Id);
            events.Add(new ConditionRemoved(caster.Id, held.Definition.Id, held.Definition.Name));
        }
    }
}
