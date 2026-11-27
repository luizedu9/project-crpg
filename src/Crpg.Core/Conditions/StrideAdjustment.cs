namespace Crpg.Core.Conditions;

/// <summary>Adds <paramref name="Points"/> to each Stride action, after any <see cref="StrideModifier"/> (Buoyant: +2).</summary>
public sealed record StrideAdjustment(int Points) : ConditionEffect;
