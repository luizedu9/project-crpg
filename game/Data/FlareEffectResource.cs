using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Flare and Blinding Flash effect content (Rulebook §15): lights the darkness near its target; Flare also ends Veiled in
/// its area and may aim at a unit in darkness.
/// </summary>
[GlobalClass]
public partial class FlareEffectResource : SpellEffectResource
{
    /// <summary>Darkness within this many cells of the target clears (Flare 2, Blinding Flash 3).</summary>
    [Export] public int Radius { get; set; } = 1;

    /// <summary>Every unit caught in the area loses Veiled (Flare; not Blinding Flash).</summary>
    [Export] public bool Unveils { get; set; } = true;

    /// <summary>The target may stand in darkness out of the caster's sight (Flare; not Blinding Flash).</summary>
    [Export] public bool SeesIntoDarkness { get; set; } = true;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Radius >= 0
        ? new FlareEffect(Radius, Unveils, SeesIntoDarkness)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has a negative Radius.");
}
