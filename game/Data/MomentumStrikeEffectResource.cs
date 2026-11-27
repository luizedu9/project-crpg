using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Momentum Strike effect content (Rulebook §10): a melee weapon hit with a bonus die per N kinetic spent.</summary>
[GlobalClass]
public partial class MomentumStrikeEffectResource : SpellEffectResource
{
    /// <summary>Kinetic spent per bonus die (3; points left over add nothing).</summary>
    [Export] public int KineticPerDie { get; set; } = 3;

    /// <summary>The bonus die, e.g. <c>1d4</c>.</summary>
    [Export] public string BonusDie { get; set; } = "1d4";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        KineticPerDie > 0 && DiceExpression.TryParse(BonusDie, out var die)
            ? new MomentumStrikeEffect(KineticPerDie, die)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs a positive KineticPerDie and a valid BonusDie ('{BonusDie}').");
}
