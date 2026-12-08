namespace Crpg.Core.Magic;

/// <summary>
/// A heating effect on the target (Rulebook §9.6; <see cref="Temperature.Heat"/>): Fire spells, Kindle. Like a condition,
/// only on a Hit or with no roll — a Graze deals only damage. A single target's cell is heated too; Quench may cancel it.
/// </summary>
public sealed record HeatingEffect : SpellEffect;
