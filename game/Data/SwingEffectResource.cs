using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Swing effect content (Rulebook §10): the collision dice of the slide on oil or ice after the swing.</summary>
[GlobalClass]
public partial class SwingEffectResource : SpellEffectResource
{
    /// <summary>Collision dice when its slide on oil or ice stops early (<c>1d6</c>; + Might).</summary>
    [Export] public string CollisionDamage { get; set; } = "1d6";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        DiceExpression.TryParse(CollisionDamage, out var dice)
            ? new SwingEffect(dice)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs valid collision dice ('{CollisionDamage}').");
}
