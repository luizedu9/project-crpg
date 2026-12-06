using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Bounce effect content (Ricochet, Rulebook §10): how far the shot bounces after a Hit, and its damage there.</summary>
[GlobalClass]
public partial class BounceEffectResource : SpellEffectResource
{
    /// <summary>Most cells from the first target to the enemy it bounces to (3).</summary>
    [Export] public int Range { get; set; } = 3;

    /// <summary>The bounce's damage dice (<c>1d6</c>; + Might, without the shot's bonus).</summary>
    [Export] public string Damage { get; set; } = "1d6";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Range > 0 && DiceExpression.TryParse(Damage, out var dice)
            ? new BounceEffect(Range, dice)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs a positive Range and valid Damage dice ('{Damage}').");
}
