namespace Crpg.Core.Magic;

/// <summary>
/// Gives the target the condition <paramref name="ConditionId"/> from <c>RulesConfig.Conditions</c> (Arrest: Arrested),
/// with the caster as its source (its duration clock, Rulebook §7).
/// </summary>
public sealed record ApplyConditionEffect(string ConditionId) : SpellEffect;
