using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Permute (Rulebook §17): the target ally and the chosen allies within <see cref="Reach"/> of the caster swap
/// places in a cycle.
/// </summary>
[GlobalClass]
public partial class PermuteEffectResource : SpellEffectResource
{
    /// <summary>How far from the caster the chosen allies may be.</summary>
    [Export] public int Reach { get; set; } = 8;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => new PermuteEffect(Reach);
}
