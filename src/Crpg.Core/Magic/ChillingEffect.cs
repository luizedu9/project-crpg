namespace Crpg.Core.Magic;

/// <summary>
/// A chilling effect on the target (Rulebook §9.6; <see cref="Temperature.Chill"/>): Ice spells. Like a condition, only on
/// a Hit or with no roll — a Graze deals only damage.
/// </summary>
public sealed record ChillingEffect : SpellEffect;
