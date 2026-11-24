using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Healing effect content (Cauterize, MAGIC_SPEC §7.17): dice healed, + the caster's Might.</summary>
[GlobalClass]
public partial class HealingEffectResource : SpellEffectResource
{
    /// <summary>Healing dice (<c>1d4</c>).</summary>
    [Export] public string Amount { get; set; } = "1d4";

    /// <inheritdoc />
    public override SpellEffect ToEffect() => DiceExpression.TryParse(Amount, out var dice)
        ? new HealingEffect(dice)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has invalid healing dice '{Amount}'.");
}
