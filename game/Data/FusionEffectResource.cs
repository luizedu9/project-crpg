using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Crpg.Core.Abilities;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Fusion (Rulebook §17): the Wet target's water is used up, and every other unit within <see cref="Radius"/> takes
/// <see cref="Flash"/> Luminous.
/// </summary>
[GlobalClass]
public partial class FusionEffectResource : SpellEffectResource
{
    /// <summary>The flash's dice (no roll, no Might).</summary>
    [Export] public string Flash { get; set; } = "2d6";

    /// <summary>How far from the target the flash reaches.</summary>
    [Export] public int Radius { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => DiceExpression.TryParse(Flash, out var dice)
        ? new FusionEffect(dice, Radius, DamageType.Luminous)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has invalid flash dice '{Flash}'.");
}
