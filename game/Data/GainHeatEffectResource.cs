using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// The caster gains Heat (Rulebook §9.5): <see cref="Hit"/> on a Hit, Critical or Graze (or with no roll), per unit
/// reached, at most <see cref="Max"/> in all (0 = no cap), plus <see cref="Fixed"/> once per cast, whatever the rolls.
/// </summary>
[GlobalClass]
public partial class GainHeatEffectResource : SpellEffectResource
{
    /// <summary>Heat per unit Hit or Grazed (Ice Grasp 3).</summary>
    [Export] public int Hit { get; set; } = 2;

    /// <summary>Most Heat one cast gives across an area from <see cref="Hit"/> (Endothermic Cone 4); 0 = no cap.</summary>
    [Export] public int Max { get; set; }

    /// <summary>Heat an area cast gives once, whatever the rolls (Endothermic Cone 2; 0 = none).</summary>
    [Export] public int Fixed { get; set; }

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Hit > 0 && Max >= 0 && Fixed >= 0
        ? new GainHeatEffect(Hit, Max, Fixed)
        : throw new InvalidOperationException(
            $"Content error: {ResourcePath} needs a positive Hit and no negative Max or Fixed.");
}
