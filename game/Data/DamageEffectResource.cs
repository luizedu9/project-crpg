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

    /// <inheritdoc />
    public override SpellEffect ToEffect() => DiceExpression.TryParse(Damage, out var dice)
        ? new DamageEffect(dice)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has invalid damage '{Damage}'.");
}
