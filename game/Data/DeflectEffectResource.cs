using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Deflect effect content (Rulebook §10): Defense added against one projectile that hit.</summary>
[GlobalClass]
public partial class DeflectEffectResource : SpellEffectResource
{
    /// <summary>Defense bonus against the projectile (+4).</summary>
    [Export] public int DefenseBonus { get; set; } = 4;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => DefenseBonus > 0
        ? new DeflectEffect(DefenseBonus)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs a positive ArmorBonus.");
}
