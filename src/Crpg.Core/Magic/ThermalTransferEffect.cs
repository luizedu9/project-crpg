namespace Crpg.Core.Magic;

/// <summary>
/// Thermal Transfer (MAGIC_SPEC §7.14): moves up to <paramref name="MaxAmount"/> of the caster's thermal into the target,
/// in the direction the caster leans (hot: target +N, caster −N; cold: target −N, caster +N). The caster pays hit or
/// miss; refused at thermal 0.
/// </summary>
public sealed record ThermalTransferEffect(int MaxAmount) : SpellEffect
{
    /// <summary>The shift the target would get from a caster at <paramref name="casterThermal"/> (0 = nothing to move).</summary>
    public int TargetDelta(int casterThermal) => Math.Sign(casterThermal) * Math.Min(MaxAmount, Math.Abs(casterThermal));
}
