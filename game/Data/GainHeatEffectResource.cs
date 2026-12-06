using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// The caster gains Heat (Rulebook §9.5): <see cref="Hit"/> on a Hit or with no roll, <see cref="Graze"/> on a Graze,
/// per unit reached, at most <see cref="Max"/> in all (0 = no cap).
/// </summary>
[GlobalClass]
public partial class GainHeatEffectResource : SpellEffectResource
{
    /// <summary>Heat on a Hit (Ice Grasp 3).</summary>
    [Export] public int Hit { get; set; } = 2;

    /// <summary>Heat on a Graze (Ice Grasp 1; 0 = none).</summary>
    [Export] public int Graze { get; set; }

    /// <summary>Most Heat one cast gives across an area (Endothermic Cone 4); 0 = no cap.</summary>
    [Export] public int Max { get; set; }

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Hit > 0 && Graze >= 0 && Max >= 0
        ? new GainHeatEffect(Hit, Graze, Max)
        : throw new InvalidOperationException(
            $"Content error: {ResourcePath} needs a positive Hit and no negative Graze or Max.");
}
