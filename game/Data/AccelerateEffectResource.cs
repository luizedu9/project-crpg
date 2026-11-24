using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Accelerate Shot effect content (MAGIC_SPEC §7.9): to-hit bonus and extra damage dice for one projectile.</summary>
[GlobalClass]
public partial class AccelerateEffectResource : SpellEffectResource
{
    /// <summary>Added to the shot's d20 (+2).</summary>
    [Export] public int AttackBonus { get; set; } = 2;

    /// <summary>Extra damage dice on a hit (<c>1d4</c>, doubled on a critical).</summary>
    [Export] public string BonusDamage { get; set; } = "1d4";

    /// <inheritdoc />
    public override SpellEffect ToEffect() => DiceExpression.TryParse(BonusDamage, out var dice)
        ? new AccelerateEffect(AttackBonus, dice)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has invalid bonus dice '{BonusDamage}'.");
}
