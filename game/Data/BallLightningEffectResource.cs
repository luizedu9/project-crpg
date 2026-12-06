using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Ball Lightning effect content (Rulebook §14): an orb on an empty cell that strikes the nearest Charged or Wet enemy at
/// the next round ends.
/// </summary>
[GlobalClass]
public partial class BallLightningEffectResource : SpellEffectResource
{
    /// <summary>Round ends it strikes at (2).</summary>
    [Export] public int Strikes { get; set; } = 2;

    /// <summary>How far from its cell it finds a target (3).</summary>
    [Export] public int Radius { get; set; } = 3;

    /// <summary>Electric damage of a strike (<c>1d8</c>; + its caster's Might).</summary>
    [Export] public string Damage { get; set; } = "1d8";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Strikes > 0 && Radius > 0 && DiceExpression.TryParse(Damage, out var dice)
            ? new BallLightningEffect(Strikes, Radius, dice)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs positive Strikes and Radius and valid Damage dice.");
}
