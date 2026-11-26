namespace Crpg.Core.Conditions;

/// <summary>The unit can't react while it has this (Arrested): no opportunity attacks, no reaction spells (Rulebook §6.2).</summary>
public sealed record NoReactions : ConditionEffect;
