using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Absorb Impact effect content (MAGIC_SPEC §7.11): dice of melee / collision damage prevented and turned into kinetic.</summary>
[GlobalClass]
public partial class AbsorbEffectResource : SpellEffectResource
{
    /// <summary>Damage prevented (<c>1d4</c>).</summary>
    [Export] public string Reduction { get; set; } = "1d4";

    /// <inheritdoc />
    public override SpellEffect ToEffect() => DiceExpression.TryParse(Reduction, out var dice)
        ? new AbsorbEffect(dice)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has invalid reduction dice '{Reduction}'.");
}
