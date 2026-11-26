using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Thermal Tip effect content (Rulebook §12.1): heat a hit gives its target (the caster pays CasterThermal).</summary>
[GlobalClass]
public partial class ThermalTipEffectResource : SpellEffectResource
{
    /// <summary>Target heat on a hit (+2).</summary>
    [Export] public int TargetHeat { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => TargetHeat != 0
        ? new ThermalTipEffect(TargetHeat)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs a non-zero TargetHeat.");
}
