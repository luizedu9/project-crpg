using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Quicklime (Rulebook §17): against a Wet target, extra <see cref="FireDamage"/> Fire (no Might) and <see cref="Heat"/>
/// heat; it dries the target's cell without steam. Aimed at a wet cell, it only dries it.
/// </summary>
[GlobalClass]
public partial class QuicklimeEffectResource : SpellEffectResource
{
    /// <summary>Fire dice against a Wet target (<c>1d6</c>).</summary>
    [Export] public string FireDamage { get; set; } = "1d6";

    /// <summary>Heat given to a Wet target (2; half on a Graze).</summary>
    [Export] public int Heat { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Heat > 0 && DiceExpression.TryParse(FireDamage, out var fire)
        ? new QuicklimeEffect(fire, Heat)
        : throw new InvalidOperationException(
            $"Content error: {ResourcePath} needs valid fire damage and a positive heat.");
}
