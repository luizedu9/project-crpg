namespace Crpg.Core.Magic;

/// <summary>
/// Wind (Rulebook §13), a gust over the spell's area (a cone): before the rolls, every airborne effect there — steam,
/// Toxic Cloud and the weather zones but Hush — is blown away (<c>Weather.ClearAir</c>, no roll); the spell's other effects (its
/// push) resolve on each unit as usual.
/// </summary>
public sealed record WindEffect : SpellEffect;
