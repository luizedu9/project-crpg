using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Lodestone effect content (MAGIC_SPEC §7.28): cells each target is pulled and the collision dice.</summary>
[GlobalClass]
public partial class LodestoneEffectResource : SpellEffectResource
{
    /// <summary>Cells each target is pulled toward the other, at most.</summary>
    [Export] public int Cells { get; set; } = 3;

    /// <summary>Collision dice when they meet, e.g. <c>2d6</c>.</summary>
    [Export] public string CollisionDamage { get; set; } = "2d6";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Cells > 0 && DiceExpression.TryParse(CollisionDamage, out var dice)
            ? new LodestoneEffect(Cells, dice)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs positive Cells and valid collision dice ('{CollisionDamage}').");
}
