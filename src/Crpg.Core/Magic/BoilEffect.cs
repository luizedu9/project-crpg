namespace Crpg.Core.Magic;

/// <summary>
/// Boil (Rulebook §13): a cell effect — the clicked cell must be wet; it boils into steam (<c>Water.Evaporate</c>). The
/// spell never resolves against the unit on it.
/// </summary>
public sealed record BoilEffect : SpellEffect;
