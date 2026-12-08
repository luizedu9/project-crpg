using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Temperature on units is a condition, never a number (Rulebook §9.6). Applying Scorched (a heating effect) makes a unit
/// Scorched, ends its Chilled, or — when it is already Scorched — overloads it: <see cref="MagicRules.OverloadDamage"/>
/// Fire (no Might), Overheated, and Scorched ends; an Overheated unit can't become Scorched. Applying Chilled mirrors it
/// (Chilled, Frostbite, Ice; a Frostbitten unit can't become Chilled) and applies twice to a Wet unit.
/// A heating effect also removes Wet, deals Activation damage to a unit in a chemical state (§9.9), and heats the unit's
/// cell (oil ignites, ice thaws, water boils; <see cref="TerrainEffects.Heat"/>). Objects have no temperature (§4.8).
/// The caller resolves defeats.
/// </summary>
internal static class Temperature
{
    /// <summary>
    /// A heating effect on <paramref name="target"/> from <paramref name="source"/> (null: the terrain). With
    /// <paramref name="heatsCell"/> (a single target, not an area's units) its cell is heated too.
    /// </summary>
    internal static void Heat(
        BattleState state,
        Unit target,
        Unit? source,
        IDiceRoller dice,
        List<IBattleEvent> events,
        bool heatsCell = true)
    {
        var conditions = state.Rules.Conditions;
        if (!target.IsObject && target.IsAlive)
        {
            if (target.HasCondition(conditions.Scorched.Id))
            {
                Overload(state, target, conditions.Scorched, conditions.Overheated, DamageType.Fire, dice, events);
            }
            else if (target.HasCondition(conditions.Chilled.Id))
            {
                End(target, conditions.Chilled, events);
            }
            else if (!target.HasCondition(conditions.Overheated.Id)) // an Overheated unit can't be Scorched (§9.6)
            {
                StateOps.ApplyCondition(state, target, conditions.Scorched, source, events);
            }

            if (target.IsAlive && target.HasCondition(conditions.Wet.Id))
            {
                End(target, conditions.Wet, events); // a heating effect removes Wet (Rulebook §9.6)
            }

            if (target.IsAlive && target.Conditions.Any(c => c.Definition.Chemical))
            {
                // Activation (Rulebook §9.9): the heat sets off the chemistry on it, once per effect
                var damage = RollEvents.Roll(
                    target.Id, RollPurpose.ActivationDamage, state.Rules.Magic.ActivationDamage, dice, events,
                    DamageType.Chemical);
                StateOps.Damage(target, damage, DamageType.Chemical, events);
            }
        }

        if (heatsCell && !target.IsObject)
        {
            TerrainEffects.Heat(state, [target.Position], events); // oil ignites, ice thaws, water boils
        }
    }

    /// <summary>A chilling effect on <paramref name="target"/> from <paramref name="source"/> (null: the terrain); twice when Wet.</summary>
    internal static void Chill(BattleState state, Unit target, Unit? source, IDiceRoller dice, List<IBattleEvent> events)
    {
        var conditions = state.Rules.Conditions;
        if (target.IsObject || !target.IsAlive)
        {
            return;
        }

        var times = target.HasCondition(conditions.Wet.Id) ? 2 : 1; // Wet: straight to Frostbite (Rulebook §9.6)
        for (var i = 0; i < times && target.IsAlive; i++)
        {
            if (target.HasCondition(conditions.Chilled.Id))
            {
                Overload(state, target, conditions.Chilled, conditions.Frostbite, DamageType.Ice, dice, events);
            }
            else if (target.HasCondition(conditions.Scorched.Id))
            {
                End(target, conditions.Scorched, events);
            }
            else if (!target.HasCondition(conditions.Frostbite.Id)) // a Frostbitten unit can't be Chilled (§9.6)
            {
                StateOps.ApplyCondition(state, target, conditions.Chilled, source, events);
            }
        }
    }

    /// <summary>Whether <paramref name="effects"/> include a heating effect (Fire spells, Kindle, Thermite Arrows).</summary>
    internal static bool Heats(IEnumerable<SpellEffect> effects) => effects.Any(e => e is HeatingEffect);

    /// <summary>
    /// An overload (Rulebook §9.6): <paramref name="mark"/> ends, the unit gains <paramref name="result"/> (Overheated or
    /// Frostbite; not ended by the opposite effect) and takes <see cref="MagicRules.OverloadDamage"/> of
    /// <paramref name="type"/>, no Might.
    /// </summary>
    private static void Overload(
        BattleState state,
        Unit unit,
        ConditionDefinition mark,
        ConditionDefinition result,
        DamageType type,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        End(unit, mark, events);
        StateOps.ApplyCondition(state, unit, result, null, events);
        var damage = RollEvents.Roll(unit.Id, RollPurpose.OverloadDamage, state.Rules.Magic.OverloadDamage, dice, events, type);
        StateOps.Damage(unit, damage, type, events);
    }

    private static void End(Unit unit, ConditionDefinition condition, List<IBattleEvent> events)
    {
        unit.RemoveCondition(condition.Id);
        events.Add(new ConditionRemoved(unit.Id, condition.Id, condition.Name));
    }
}
