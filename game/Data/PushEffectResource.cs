using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Push effect content (Rulebook §10): cells, the collision dice and the caster's slide back on a Graze.</summary>
[GlobalClass]
public partial class PushEffectResource : SpellEffectResource
{
    /// <summary>Cells pushed (halved on a Graze; Heavy, Buoyant and Pinned change it).</summary>
    [Export] public int Cells { get; set; } = 4;

    /// <summary>Collision dice when the target stops early, e.g. <c>2d6</c>.</summary>
    [Export] public string CollisionDamage { get; set; } = "2d6";

    /// <summary>Cells the caster slides back on a Graze, without collision damage (2).</summary>
    [Export] public int GrazeRecoil { get; set; } = 2;

    /// <summary>Whether a Graze still shoves (half as far, at least 1); false: a Graze moves no one (Wind).</summary>
    [Export] public bool GrazeShoves { get; set; } = true;

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Cells > 0 && GrazeRecoil >= 0 && DiceExpression.TryParse(CollisionDamage, out var dice)
            ? new PushEffect(Cells, dice, GrazeRecoil, GrazeShoves)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs positive Cells, a GrazeRecoil of 0 or more and valid collision " +
                $"dice ('{CollisionDamage}').");
}
