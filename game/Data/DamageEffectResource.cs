using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Spell damage effect content: dice like a weapon (rolled twice on a critical).</summary>
[GlobalClass]
public partial class DamageEffectResource : SpellEffectResource
{
    /// <summary>Damage dice, e.g. <c>1d6+2</c>.</summary>
    [Export] public string Damage { get; set; } = "1d6";

    /// <summary>A condition that raises the dice to <see cref="BoostedDamage"/> (Crush: <c>heavy</c>); empty = none.</summary>
    [Export] public string BoostCondition { get; set; } = "";

    /// <summary>The dice against a target with <see cref="BoostCondition"/> (Crush: <c>3d6</c>).</summary>
    [Export] public string BoostedDamage { get; set; } = "";

    /// <inheritdoc />
    public override SpellEffect ToEffect()
    {
        if (!DiceExpression.TryParse(Damage, out var dice))
        {
            throw new InvalidOperationException($"Content error: {ResourcePath} has invalid damage '{Damage}'.");
        }

        if (BoostCondition.Length == 0)
        {
            return new DamageEffect(dice);
        }

        return DiceExpression.TryParse(BoostedDamage, out var boosted)
            ? new DamageEffect(dice) { BoostCondition = BoostCondition, BoostedDamage = boosted }
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} has a boost condition but invalid boosted damage '{BoostedDamage}'.");
    }
}
