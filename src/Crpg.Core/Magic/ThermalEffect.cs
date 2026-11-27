namespace Crpg.Core.Magic;

/// <summary>Shift the target's thermal by <paramref name="TargetDelta"/> (clamped), e.g. Thermal Bolt +3, Ice Grasp −3.</summary>
public sealed record ThermalEffect(int TargetDelta) : SpellEffect;
