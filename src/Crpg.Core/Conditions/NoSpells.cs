namespace Crpg.Core.Conditions;

/// <summary>
/// The holder can't cast spells, Reaction spells included (Silenced, Rulebook §7, §15); weapon attacks, items and aid
/// still work. A unit inside a Hush is silenced the same way (<c>Magic.Waves.IsSilenced</c>).
/// </summary>
public sealed record NoSpells : ConditionEffect;
