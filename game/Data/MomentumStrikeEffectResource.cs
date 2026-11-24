using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Momentum Strike effect content (MAGIC_SPEC §7.8): a melee weapon hit with +1 damage per N kinetic spent.</summary>
[GlobalClass]
public partial class MomentumStrikeEffectResource : SpellEffectResource
{
    /// <summary>Kinetic spent per +1 damage (2; an odd point left over is lost).</summary>
    [Export] public int KineticPerDamage { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => KineticPerDamage > 0
        ? new MomentumStrikeEffect(KineticPerDamage)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs positive KineticPerDamage.");
}
