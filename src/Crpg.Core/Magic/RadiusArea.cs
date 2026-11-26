using Crpg.Core.Grid;

namespace Crpg.Core.Magic;

/// <summary>
/// Every cell within octagonal distance <paramref name="Radius"/> of the clicked cell, in its sight (Flashpoint: radius 1 =
/// the cell and its 8 neighbours).
/// </summary>
public sealed record RadiusArea(int Radius) : SpellArea
{
    /// <inheritdoc />
    public override IReadOnlyList<GridPos> Cells(GridMap map, GridPos caster, GridPos clicked)
    {
        var cells = new List<GridPos>();
        for (var dy = -Radius; dy <= Radius; dy++)
        {
            for (var dx = -Radius; dx <= Radius; dx++)
            {
                var cell = clicked.Offset(dx, dy);
                if (Octagonal.Distance(clicked, cell) <= Radius)
                {
                    cells.Add(cell);
                }
            }
        }

        return Visible(map, clicked, cells);
    }
}
