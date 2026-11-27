namespace Crpg.Core.Magic;

/// <summary>
/// Condense (Rulebook §13): the clicked cell — dry, walkable, no object; a unit may stand there — and up to
/// <paramref name="MaxCells"/> dry cells next to it picked by the caster become wet. A cell effect: the spell never
/// resolves against the unit on it.
/// </summary>
public sealed record CondenseEffect(int MaxCells = 2) : SpellEffect, ICellChoice;
