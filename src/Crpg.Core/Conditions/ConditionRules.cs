using Crpg.Core.Abilities;

namespace Crpg.Core.Conditions;

/// <summary>How active conditions change rule numbers. The only place rules read condition effects.</summary>
public static class ConditionRules
{
    /// <summary>
    /// Movement points per Stride action from <paramref name="stride"/> (Rulebook §4.3, §7): 0 with a
    /// <see cref="NoStride"/> effect (Levitated, Pinned); otherwise every <see cref="StrideModifier"/> in order (Arrested,
    /// Heavy halve it), then every <see cref="StrideAdjustment"/> (Buoyant +2), never below 0.
    /// </summary>
    public static int ModifyStride(IEnumerable<ActiveCondition> conditions, int stride)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        var effects = conditions.SelectMany(c => c.Definition.Effects).ToList();
        if (effects.OfType<NoStride>().Any())
        {
            return 0;
        }

        var scaled = effects.OfType<StrideModifier>().Aggregate(stride, (value, modifier) => modifier.Apply(value));
        return Math.Max(0, scaled + effects.OfType<StrideAdjustment>().Sum(a => a.Points));
    }

    /// <summary>
    /// The Defense bonus against attacks of <paramref name="delivery"/>: the highest positive <see cref="DefenseModifier"/>
    /// (Cryo Shell, Stoneskin) — bonuses don't stack (Rulebook §2.2); 0 when none.
    /// </summary>
    public static int DefenseBonus(IEnumerable<ActiveCondition> conditions, Delivery delivery) =>
        Modifiers(conditions, delivery).Where(b => b > 0).DefaultIfEmpty(0).Max();

    /// <summary>The Defense penalties against attacks of <paramref name="delivery"/> (Corroded), all summed (negative or 0).</summary>
    public static int DefensePenalty(IEnumerable<ActiveCondition> conditions, Delivery delivery) =>
        Modifiers(conditions, delivery).Where(b => b < 0).Sum();

    private static IEnumerable<int> Modifiers(IEnumerable<ActiveCondition> conditions, Delivery delivery)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions
            .SelectMany(c => c.Definition.Effects.OfType<DefenseModifier>())
            .Where(m => m.Delivery is null || m.Delivery == delivery)
            .Select(m => m.Bonus);
    }

    /// <summary>
    /// What the target's conditions add to attack rolls of <paramref name="delivery"/> against it: every
    /// <see cref="IncomingAttackModifier"/> (Levitated: ranged +2).
    /// </summary>
    public static int IncomingAttackBonus(IEnumerable<ActiveCondition> conditions, Delivery delivery)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions.SelectMany(c => c.Definition.Effects.OfType<IncomingAttackModifier>())
            .Where(m => m.Delivery == delivery)
            .Sum(m => m.Bonus);
    }

    /// <summary>Whether the holder can make and receive melee attacks: false with <see cref="NoMeleeAttacks"/> (Levitated).</summary>
    public static bool AllowsMeleeAttacks(IEnumerable<ActiveCondition> conditions)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return !conditions.Any(c => c.Definition.Effects.OfType<NoMeleeAttacks>().Any());
    }

    /// <summary>What the conditions add to the holder's attack rolls: every <see cref="AttackRollModifier"/> (Dazzled −2).</summary>
    public static int AttackRollBonus(IEnumerable<ActiveCondition> conditions)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions.SelectMany(c => c.Definition.Effects.OfType<AttackRollModifier>()).Sum(m => m.Bonus);
    }

    /// <summary>
    /// Whether the holder's attack dealing physical (<paramref name="physicalDamage"/> true) or other damage is
    /// downgraded one tier (<see cref="AttackDowngrade"/>: Frostbite, Overheated — Rulebook §2.2).
    /// </summary>
    public static bool DowngradesAttack(IEnumerable<ActiveCondition> conditions, bool physicalDamage)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions.SelectMany(c => c.Definition.Effects.OfType<AttackDowngrade>())
            .Any(d => d.Physical == physicalDamage);
    }

    /// <summary>The holder's Corruption: the stacks of its <see cref="HpCastingMultiplier"/> conditions (Rulebook §9.3).</summary>
    public static int Corruption(IEnumerable<ActiveCondition> conditions)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions.Where(c => c.Definition.Effects.OfType<HpCastingMultiplier>().Any()).Sum(c => c.Stacks);
    }

    /// <summary>
    /// The cells of a shove, pull or slide on the holder (Rulebook §4.4): 0 with <see cref="NoForcedMovement"/> (Pinned);
    /// otherwise every <see cref="ForcedMovementModifier"/> in order (Heavy ½, Buoyant × 2), rounded down.
    /// </summary>
    public static int ModifyForcedMovement(IEnumerable<ActiveCondition> conditions, int cells)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        var effects = conditions.SelectMany(c => c.Definition.Effects).ToList();
        return effects.OfType<NoForcedMovement>().Any() ? 0
            : effects.OfType<ForcedMovementModifier>().Aggregate(cells, (value, modifier) => modifier.Apply(value));
    }

    /// <summary>Whether collisions the holder takes part in double their dice (<see cref="DoublesCollisionDice"/>: Heavy).</summary>
    public static bool DoublesCollisionDice(IEnumerable<ActiveCondition> conditions) =>
        conditions.Any(c => c.Definition.Effects.OfType<DoublesCollisionDice>().Any());

    /// <summary>Whether the holder ignores ground states (<see cref="IgnoresGroundStates"/>: Buoyant, Levitated).</summary>
    public static bool IgnoresGroundStates(IEnumerable<ActiveCondition> conditions) =>
        conditions.Any(c => c.Definition.Effects.OfType<IgnoresGroundStates>().Any());

    /// <summary>False while a condition with <see cref="NoReactions"/> is active (Arrested).</summary>
    public static bool AllowsReactions(IEnumerable<ActiveCondition> conditions)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return !conditions.Any(c => c.Definition.Effects.OfType<NoReactions>().Any());
    }

    /// <summary>Whether a unit with <paramref name="conditions"/> can use ranged abilities (Blind: no).</summary>
    public static bool AllowsRangedAttacks(IEnumerable<ActiveCondition> conditions) =>
        !conditions.Any(c => c.Definition.Effects.OfType<NoRangedAttacks>().Any());

    /// <summary>Whether a unit with <paramref name="conditions"/> provokes opportunity attacks when it moves (Slipstream: no).</summary>
    public static bool ProvokesOpportunityAttacks(IEnumerable<ActiveCondition> conditions) =>
        !conditions.Any(c => c.Definition.Effects.OfType<NoOpportunityAttacks>().Any());

    /// <summary>Whether lightning conducts through a unit with <paramref name="conditions"/> (Wet, Rulebook §4.9).</summary>
    public static bool ConductsLightning(IEnumerable<ActiveCondition> conditions) =>
        conditions.Any(c => c.Definition.Effects.OfType<ConductsLightning>().Any());

    /// <summary>The auras the conditions give their holder (Magnetic Aura's <see cref="ChargeAura"/>).</summary>
    public static IEnumerable<ChargeAura> Auras(IEnumerable<ActiveCondition> conditions)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions.SelectMany(c => c.Definition.Effects.OfType<ChargeAura>());
    }

    /// <summary>The reach of the holder's <see cref="Veil"/> (Veiled: 1), or null when it isn't veiled.</summary>
    public static int? VeilReach(IEnumerable<ActiveCondition> conditions)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions.SelectMany(c => c.Definition.Effects.OfType<Veil>()).Select(v => (int?)v.Reach).Min();
    }

    /// <summary>The light auras the conditions give their holder (Luminous Aura's <see cref="LightAura"/>).</summary>
    public static IEnumerable<LightAura> LightAuras(IEnumerable<ActiveCondition> conditions)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions.SelectMany(c => c.Definition.Effects.OfType<LightAura>());
    }
}
