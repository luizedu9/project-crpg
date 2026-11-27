using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Spell effect content: shift the target's thermal (Thermal Bolt +3, Ice Grasp −3).</summary>
[GlobalClass]
public partial class ThermalEffectResource : SpellEffectResource
{
    /// <summary>Added to the target's thermal (clamped).</summary>
    [Export] public int TargetDelta { get; set; }

    /// <inheritdoc />
    public override SpellEffect ToEffect() => new ThermalEffect(TargetDelta);
}
