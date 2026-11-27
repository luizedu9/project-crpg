using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Bulwark effect content (Rulebook §16): Defense added against one ranged attack, before its roll.</summary>
[GlobalClass]
public partial class BulwarkEffectResource : SpellEffectResource
{
    /// <summary>Defense bonus against the attack (+4).</summary>
    [Export] public int DefenseBonus { get; set; } = 4;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => DefenseBonus > 0
        ? new BulwarkEffect(DefenseBonus)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs a positive DefenseBonus.");
}
