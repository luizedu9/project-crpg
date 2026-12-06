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

    /// <summary>An object takes this many times the damage, before its Resistance (Acid Flask: 2, Rulebook §16).</summary>
    [Export] public int ObjectMultiplier { get; set; } = 1;

    /// <summary>The caster's Might is added (off for Conflagration's <c>1d6</c> Fire, Rulebook §12).</summary>
    [Export] public bool AddsMight { get; set; } = true;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => ObjectMultiplier >= 1
        ? Parsed() with { ObjectMultiplier = ObjectMultiplier, AddsMight = AddsMight }
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs an ObjectMultiplier of 1 or more.");

    private DamageEffect Parsed()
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
