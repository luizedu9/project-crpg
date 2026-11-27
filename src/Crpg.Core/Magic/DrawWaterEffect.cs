namespace Crpg.Core.Magic;

/// <summary>
/// Draw Water (Rulebook §13): a cell effect — the clicked cell must be dry, walkable and free of objects; the first water
/// the cost took lands there, and with 2 the second lands on one dry cell next to it that the caster picks
/// (<paramref name="MaxCells"/>; unpicked, it follows the placement rule, Rulebook §4.9). The spell never resolves
/// against the unit on that cell.
/// </summary>
public sealed record DrawWaterEffect(int MaxCells = 1) : SpellEffect, ICellChoice;
