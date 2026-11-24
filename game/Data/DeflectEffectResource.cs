using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Deflect effect content (MAGIC_SPEC §7.10): AC added against one projectile that hit.</summary>
[GlobalClass]
public partial class DeflectEffectResource : SpellEffectResource
{
    /// <summary>AC bonus against the projectile (+4).</summary>
    [Export] public int ArmorBonus { get; set; } = 4;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => ArmorBonus > 0
        ? new DeflectEffect(ArmorBonus)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs a positive ArmorBonus.");
}
