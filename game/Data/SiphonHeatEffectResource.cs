using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Siphon Heat (Rulebook §12): ends a unit's Overheated or Scorched, or puts out a burning cell, for Heat.
/// </summary>
[GlobalClass]
public partial class SiphonHeatEffectResource : SpellEffectResource
{
    /// <summary>Heat from a Scorched unit or a burning cell (2).</summary>
    [Export] public int Heat { get; set; } = 2;

    /// <summary>Heat from an Overheated unit (3).</summary>
    [Export] public int OverheatedHeat { get; set; } = 3;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Heat > 0 && OverheatedHeat > 0
        ? new SiphonHeatEffect(Heat, OverheatedHeat)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs positive Heat and OverheatedHeat.");
}
