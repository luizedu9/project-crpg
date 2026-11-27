namespace Crpg.Core.Conditions;

/// <summary>The unit can't Stride while it has this (Levitated, Pinned): each Stride action gives 0 points.</summary>
public sealed record NoStride : ConditionEffect;
