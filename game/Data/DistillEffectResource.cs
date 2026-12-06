using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Distill (Rulebook §16): Solvent from an adjacent Poisoned unit, the Toxic Cloud the caster stands in, or an adjacent wet
/// cell.
/// </summary>
[GlobalClass]
public partial class DistillEffectResource : SpellEffectResource
{
    /// <summary>Solvent gained (1).</summary>
    [Export] public int Amount { get; set; } = 1;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Amount > 0
        ? new DistillEffect(Amount)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs an amount.");
}
