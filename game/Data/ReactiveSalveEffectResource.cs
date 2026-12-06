using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Reactive Salve (Rulebook §16), a Reaction: an ally within <see cref="Reach"/> has just taken damage; heal it
/// <see cref="Amount"/> + Might.
/// </summary>
[GlobalClass]
public partial class ReactiveSalveEffectResource : SpellEffectResource
{
    /// <summary>Healing dice (<c>1d4</c>; + the reactor's Might).</summary>
    [Export] public string Amount { get; set; } = "1d4";

    /// <summary>How far the hurt ally may be (3).</summary>
    [Export] public int Reach { get; set; } = 3;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => DiceExpression.TryParse(Amount, out var dice) && Reach > 0
        ? new ReactiveSalveEffect(dice, Reach)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs healing dice and a reach.");
}
