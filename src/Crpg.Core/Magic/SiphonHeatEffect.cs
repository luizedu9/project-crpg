namespace Crpg.Core.Magic;

/// <summary>
/// Siphon Heat (Rulebook §12), a cell spell with no roll: on the clicked cell a Scorched or Overheated unit loses that
/// condition (Overheated first) and the caster gains <paramref name="Heat"/> (<paramref name="OverheatedHeat"/> from
/// Overheated); otherwise the cell's fire goes out (that cell only) for <paramref name="Heat"/>. The validator refuses any
/// other cell (<c>InvalidTarget</c>).
/// </summary>
public sealed record SiphonHeatEffect(int Heat, int OverheatedHeat) : SpellEffect;
