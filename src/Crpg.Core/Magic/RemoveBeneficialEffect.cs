namespace Crpg.Core.Magic;

/// <summary>
/// Alkahest (Rulebook §16): on a Hit (not a Graze) the target loses every beneficial condition
/// (<c>ConditionDefinition.Beneficial</c>: Hardened, Braced, Veiled…).
/// </summary>
public sealed record RemoveBeneficialEffect : SpellEffect;
