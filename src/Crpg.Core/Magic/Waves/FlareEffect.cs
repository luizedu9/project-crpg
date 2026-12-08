namespace Crpg.Core.Magic;

/// <summary>
/// Flare and Blinding Flash (Rulebook §15), on an area around a unit: before its units are rolled against, the darkness
/// within <paramref name="Radius"/> of the target goes away; with <paramref name="Unveils"/> (Flare) every unit caught in
/// the area loses Veiled, whatever its roll. With <paramref name="SeesIntoDarkness"/> (Flare) the target may stand in
/// darkness out of the caster's sight (the validator skips line of sight then).
/// </summary>
public sealed record FlareEffect(int Radius = 1, bool Unveils = true, bool SeesIntoDarkness = true) : SpellEffect;
