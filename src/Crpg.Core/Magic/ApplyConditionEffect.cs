namespace Crpg.Core.Magic;

/// <summary>
/// Gives the target the condition <paramref name="ConditionId"/> from <c>RulesConfig.Conditions</c> (Arrest: Arrested),
/// lasting longer by the caster's Intellect bonus (PROJECT_SPEC §3.14).
/// </summary>
public sealed record ApplyConditionEffect(string ConditionId) : SpellEffect;
