namespace Crpg.Core.Magic;

/// <summary>
/// Ends the condition <paramref name="ConditionId"/> on the target, if it has it: on a Hit or Critical, and with
/// <paramref name="OnGraze"/> on a Graze too (Detonate, Shatter: Rulebook §12).
/// </summary>
public sealed record RemoveConditionEffect(string ConditionId, bool OnGraze = false) : SpellEffect;
