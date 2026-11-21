using Crpg.Core.Battle.Validation;
using Crpg.Core.Magic;

namespace Crpg.Core.Battle;

/// <summary>Numbers for the targeting UI (spec §3.7, §4), computed by the same validator as execution.</summary>
/// <param name="IsValid">Whether using the ability on the target would be accepted now.</param>
/// <param name="Reason">Why not, when invalid.</param>
/// <param name="HasLineOfSight">Whether the target cell is visible from the user.</param>
/// <param name="HitChance">0..1 chance to hit the unit on the target cell; 0 when there is none.</param>
/// <param name="MinDamage">Lowest non-critical damage.</param>
/// <param name="MaxDamage">Highest non-critical damage (spells: the damage effect, or Push's collision dice).</param>
/// <param name="Cost">For spells, the energy that would be paid now (or why it can't); null for weapon abilities.</param>
public sealed record AbilityPreview(
    bool IsValid,
    ValidationReason Reason,
    bool HasLineOfSight,
    double HitChance,
    int MinDamage,
    int MaxDamage,
    CostPlan? Cost = null);
