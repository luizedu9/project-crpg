using Crpg.Core.Grid;

namespace Crpg.Core.Magic;

/// <summary>
/// A ray from the caster through the clicked cell at any angle (Lightning Bolt, Rulebook §4.7): every cell the straight
/// line enters within <paramref name="Length"/> of the caster (a radius), not the caster's, stopping at walls and the map
/// edge (<see cref="LineOfSight.Ray"/>). Unlike a <see cref="LineArea"/>, it isn't snapped to the 8 directions. The cells
/// come in line order, nearest first.
/// </summary>
public sealed record RayArea(int Length) : SpellArea
{
    /// <inheritdoc />
    public override IReadOnlyList<GridPos> Cells(GridMap map, GridPos caster, GridPos clicked) =>
        LineOfSight.Ray(map, caster, clicked, Length);
}
