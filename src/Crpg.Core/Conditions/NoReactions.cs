namespace Crpg.Core.Conditions;

/// <summary>The unit can't react while it has this (Arrested): no opportunity attacks, no reaction spells (spec §3.9).</summary>
public sealed record NoReactions : ConditionEffect;
