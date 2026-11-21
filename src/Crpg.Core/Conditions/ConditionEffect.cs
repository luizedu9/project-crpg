namespace Crpg.Core.Conditions;

/// <summary>One thing a condition changes while active. Rules ask <see cref="ConditionRules"/>, never a specific condition.</summary>
public abstract record ConditionEffect;
