using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// What an area spell (Rulebook §4.7) would reach if cast now (PROJECT_SPEC §5): each unit it would resolve, with the
/// same odds as execution (Rulebook §2.2, §2.4), and the damage range of its dice.
/// </summary>
/// <param name="Units">The units reached, in cell order.</param>
/// <param name="MinDamage">Lowest non-critical damage (0 when the spell deals none).</param>
/// <param name="MaxDamage">Highest non-critical damage (0 when the spell deals none).</param>
public sealed record AreaPreview(IReadOnlyList<AreaPreviewUnit> Units, int MinDamage, int MaxDamage);

/// <summary>One unit an area spell reaches.</summary>
/// <param name="Unit">The unit.</param>
/// <param name="Rolled">Whether the spell rolls against it (false: objects, beneficial effects on allies — automatic).</param>
/// <param name="HitChance">0..1 chance of a Hit or a Critical; 1 when not rolled.</param>
/// <param name="GrazeChance">0..1 chance of a Graze (half damage, no conditions).</param>
public sealed record AreaPreviewUnit(UnitId Unit, bool Rolled, double HitChance, double GrazeChance);
