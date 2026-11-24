namespace Crpg.Core.Magic;

/// <summary>
/// Draw Water (MAGIC_SPEC §7.31): a cell effect — the clicked cell must be dry, walkable and free of ambient objects; the
/// water the cost took lands there (and spills next to it). The spell never resolves against the unit on that cell.
/// </summary>
public sealed record DrawWaterEffect : SpellEffect;
