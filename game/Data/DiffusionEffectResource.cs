using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Diffusion (Rulebook §17): the target's chemical conditions spread to the enemies within <see cref="Radius"/> of it.
/// </summary>
[GlobalClass]
public partial class DiffusionEffectResource : SpellEffectResource
{
    /// <summary>How far from the target the conditions spread.</summary>
    [Export] public int Radius { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => new DiffusionEffect(Radius);
}
