namespace Crpg.Core.Magic;

/// <summary>Shift the target's thermal by <paramref name="TargetDelta"/> (clamped), e.g. Fire Bolt +2, Ice Bolt −2.</summary>
public sealed record ThermalEffect(int TargetDelta) : SpellEffect;
