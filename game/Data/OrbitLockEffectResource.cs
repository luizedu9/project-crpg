using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Orbit Lock's effect content (Rulebook §11): the two targets, both Hit, are linked and drawn together; when they meet
/// each takes the damage and gains the condition.
/// </summary>
[GlobalClass]
public partial class OrbitLockEffectResource : SpellEffectResource
{
    /// <summary>Damage to each when they meet (<c>2d6</c>; + Might, one roll).</summary>
    [Export] public string Damage { get; set; } = "2d6";

    /// <summary>Cells each slides toward the other when cast (2).</summary>
    [Export] public int CastCells { get; set; } = 2;

    /// <summary>Cells each slides toward the other at each round end (1).</summary>
    [Export] public int RoundCells { get; set; } = 1;

    /// <summary>Round ends the link lasts (2).</summary>
    [Export] public int Rounds { get; set; } = 2;

    /// <summary>The condition meeting gives both (<c>pinned</c>).</summary>
    [Export] public string Condition { get; set; } = "pinned";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        CastCells >= 0 && RoundCells >= 0 && Rounds >= 1 && Condition.Length > 0
        && DiceExpression.TryParse(Damage, out var damage)
            ? new OrbitLockEffect(damage, CastCells, RoundCells, Rounds, Condition)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs valid damage dice, cells of 0 or more, at least one round and a " +
                "condition.");
}
