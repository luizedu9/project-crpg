namespace Crpg.Core.Magic;

/// <summary>
/// Flare (Rulebook §15), on an area around a unit: before its units are rolled against, the darkness within
/// <paramref name="Radius"/> of the target goes away and every unit caught in the area loses Veiled, whatever its roll.
/// The target may stand in darkness out of the caster's sight (the validator skips line of sight then).
/// </summary>
public sealed record FlareEffect(int Radius = 1) : SpellEffect;
