using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Gravitic Pull effect content (Rulebook §11): cells pulled toward the caster, on a Graze, and the collision dice.</summary>
[GlobalClass]
public partial class PullEffectResource : SpellEffectResource
{
    /// <summary>Cells pulled (3; Heavy, Buoyant and Pinned change it).</summary>
    [Export] public int Cells { get; set; } = 3;

    /// <summary>Cells pulled on a Graze (1).</summary>
    [Export] public int GrazeCells { get; set; } = 1;

    /// <summary>Collision dice when the target stops early (not beside the caster), e.g. <c>1d6</c>; + Might.</summary>
    [Export] public string CollisionDamage { get; set; } = "2d6";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Cells > 0 && GrazeCells >= 0 && DiceExpression.TryParse(CollisionDamage, out var dice)
            ? new PullEffect(Cells, GrazeCells, dice)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs positive Cells, GrazeCells of 0 or more and valid collision dice " +
                $"('{CollisionDamage}').");
}
