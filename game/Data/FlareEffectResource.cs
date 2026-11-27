using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Flare effect content (Rulebook §15): lights the darkness near its target and ends Veiled in its area.</summary>
[GlobalClass]
public partial class FlareEffectResource : SpellEffectResource
{
    /// <summary>Darkness within this many cells of the target clears (1).</summary>
    [Export] public int Radius { get; set; } = 1;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Radius >= 0
        ? new FlareEffect(Radius)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has a negative Radius.");
}
