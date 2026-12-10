using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Synthesize (Rulebook §16): the caster gains <see cref="Amount"/> random components that aren't full.</summary>
[GlobalClass]
public partial class SynthesizeEffectResource : SpellEffectResource
{
    /// <summary>How many components, one at a time (3).</summary>
    [Export] public int Amount { get; set; } = 3;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Amount > 0
        ? new SynthesizeEffect(Amount)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs an amount.");
}
