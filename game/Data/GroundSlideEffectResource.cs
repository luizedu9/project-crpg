using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Ground Slide effect content (Rulebook §16): carry the target up to this many cells in a straight line.</summary>
[GlobalClass]
public partial class GroundSlideEffectResource : SpellEffectResource
{
    /// <summary>Most cells carried (3).</summary>
    [Export] public int Cells { get; set; } = 3;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Cells > 0
        ? new GroundSlideEffect(Cells)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs a positive Cells.");
}
