namespace Crpg.Core.Magic;

/// <summary>
/// Draw Water (Rulebook §13): a cell effect — the clicked cell must be dry, walkable and free of objects; the
/// water the cost took lands there (and spills next to it). The spell never resolves against the unit on that cell.
/// </summary>
public sealed record DrawWaterEffect : SpellEffect;
