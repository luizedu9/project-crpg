using Crpg.Core.Abilities;
using Crpg.Core.Conditions;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// How much a condition hurts (positive) or helps (negative) its bearer, read from its effects, never from its id
/// (Rulebook §7, PROJECT_SPEC §4.8). Weights are AI tuning, on the same scale as <see cref="AiScoring"/> (1 point of
/// average damage = 0.5).
/// </summary>
internal static class ConditionValue
{
    /// <summary>Enemies beyond this distance don't make a defensive condition worth casting.</summary>
    internal const int ThreatRange = 6;

    /// <summary>
    /// The harm of <paramref name="condition"/> to <paramref name="bearer"/> now: downgrades (only of attacks it has), roll and Defense penalties,
    /// lost Stride, tokens or reactions, Blind for a unit with ranged options, Silenced for a caster, poison; negative for protection (Defense only
    /// while an enemy is within <see cref="ThreatRange"/>), Veiled, auras, Slipstream and the riders on the next projectile
    /// or weapon attack (only when the bearer has one to use).
    /// </summary>
    internal static double Harm(AiContext context, ConditionDefinition condition, Unit bearer)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return condition.Effects.Sum(effect => Harm(context, effect, bearer));
    }

    private static double Harm(AiContext context, ConditionEffect effect, Unit bearer) => effect switch
    {
        AttackDowngrade d => HasAttacks(bearer, d.Physical) ? 3 : 0,
        AttackRollModifier m => -m.Bonus * 0.75,
        DefenseModifier { Bonus: > 0 } d => Threatened(context, bearer) ? -d.Bonus * 0.75 : 0,
        DefenseModifier d => -d.Bonus * 0.75,
        StrideModifier s when s.Numerator < s.Denominator => 1,
        StrideAdjustment a => -a.Points * 0.25,
        NoStride => 2,
        NoReactions => 0.5,
        NoRangedAttacks => bearer.Abilities.Any(a => a.Delivery == Delivery.Ranged && !a.IsReaction) ? 2.5 : 0.5,
        NoSpells => bearer.Abilities.Any(a => a.IsSpell && !a.IsReaction) ? 2.5 : 0, // Silenced (Rulebook §15)
        DelayedBlast b => (b.Damage.Min + b.Damage.Max) / 2.0 * AiScoring.DamageWeight, // Unstable (Rulebook §7)
        IncomingAttackModifier i => i.Bonus * 0.5,
        StartOfTurnDamage d => (d.Damage.Min + d.Damage.Max) / 2.0 * AiScoring.DamageWeight * 2,
        DoublesCollisionDice => 0.5,
        ConductsLightning => 1,
        IgnoresGroundStates => -0.5,
        NoOpportunityAttacks => -1,
        Veil => Threatened(context, bearer) ? -2 : 0,
        ProjectileChill => HasProjectile(bearer) && CanAttackAfter(bearer) ? -1.5 : 0,
        WeaponHeat => bearer.Abilities.Any(a => a.IsAttack) && CanAttackAfter(bearer) ? -1.5 : 0, // Searing Weapon
        ProjectileBoost b => HasProjectile(bearer) ? -(b.AttackBonus * 0.75) - 1 : 0, // Accelerated (Rulebook §10)
        AbsorbsImpact => Threatened(context, bearer) ? -1.5 : 0, // Braced
        MeleeBonusDamage => -1, // Launched
        WeaponCondition => bearer.Abilities.Any(a => a.IsAttack) && CanAttackAfter(bearer) ? -1.5 : 0,
        TokenLoss t => t.Tokens * 3, // Stunned: an action lost (Rulebook §7)
        Superconducts => -1, // jumps through, harmless to its caster's lightning (Rulebook §7)
        _ => 0, // mixed or no effect by itself (Levitated's melee ban, Heavy's shoves, Charged, Scorched and Chilled)
    };

    private static bool Threatened(AiContext context, Unit bearer) =>
        AiTactics.Enemies(context, bearer).Any(e => Octagonal.Distance(e.Position, bearer.Position) <= ThreatRange);

    /// <summary>Whether the bearer has a damaging attack or spell of that kind (physical or not) for a downgrade to spoil.</summary>
    private static bool HasAttacks(Unit bearer, bool physical) =>
        bearer.Abilities.Any(a => !a.IsReaction && a.DealsDamage && (a.DamageType == DamageType.Physical) == physical);

    /// <summary>A rider is used up by the next attack: worth casting only with a token left to make it (◆ cast + ◆ attack).</summary>
    private static bool CanAttackAfter(Unit bearer) => bearer.Resources.Tokens >= 2;

    private static bool HasProjectile(Unit bearer) =>
        bearer.Abilities.Any(a => a.IsAttack && a.IsPhysicalProjectile
            && (a.Ammunition is not { } ammo || bearer.Inventory.HasAmmunition(ammo)));
}
