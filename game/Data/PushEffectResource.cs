using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Push effect content (MAGIC_SPEC §7.1): cells and the fixed collision dice.</summary>
[GlobalClass]
public partial class PushEffectResource : SpellEffectResource
{
    /// <summary>Cells pushed (split by the mass rule).</summary>
    [Export] public int Cells { get; set; } = 4;

    /// <summary>Collision dice when the target stops early, e.g. <c>2d6</c>.</summary>
    [Export] public string CollisionDamage { get; set; } = "2d6";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Cells > 0 && DiceExpression.TryParse(CollisionDamage, out var dice)
            ? new PushEffect(Cells, dice)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs positive Cells and valid collision dice ('{CollisionDamage}').");
}
