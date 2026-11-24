namespace Crpg.Core.Magic;

/// <summary>Ends the condition <paramref name="ConditionId"/> on the target, if it has it (Detonate, Shatter).</summary>
public sealed record RemoveConditionEffect(string ConditionId) : SpellEffect;
