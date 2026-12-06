namespace Crpg.Core.Magic;

/// <summary>
/// Solidify (Rulebook §17): the target cell and the chosen ones (<see cref="ICellChoice"/>; at most <paramref name="Cells"/>
/// in all, empty, holding water, ice or oil, in range, one connected group) become stone walls: every
/// <paramref name="SectionCells"/> cells in pick order form one neutral object <paramref name="Id"/> with
/// <paramref name="SectionHp"/> HP (a shorter last section: its share). A destroyed section leaves bare ground; they stay
/// after combat.
/// </summary>
public sealed record SolidifyEffect(string Id, string Name, int SectionHp = 30, int SectionCells = 3, int Cells = 9)
    : SpellEffect, ICellChoice
{
    /// <inheritdoc/>
    public int MaxCells => Cells - 1;
}
