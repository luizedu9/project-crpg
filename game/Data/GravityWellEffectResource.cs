using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Gravity Well effect content (Rulebook §11), on an area spell: cells each unit slides toward the center, on a Graze,
/// and the damage a moved unit takes.
/// </summary>
[GlobalClass]
public partial class GravityWellEffectResource : SpellEffectResource
{
    /// <summary>Cells slid toward the center (2).</summary>
    [Export] public int Cells { get; set; } = 2;

    /// <summary>Cells slid on a Graze (1).</summary>
    [Export] public int GrazeCells { get; set; } = 1;

    /// <summary>Damage dice to a unit moved at least 1 cell (<c>1d8</c>; + Might, half on a Graze); empty: none.</summary>
    [Export] public string Damage { get; set; } = "2d6";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Cells > 0 && GrazeCells >= 0 && (Damage.Length == 0 || DiceExpression.TryParse(Damage, out _))
            ? new GravityWellEffect(Cells, GrazeCells, Damage.Length == 0 ? null : DiceExpression.Parse(Damage))
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs positive Cells, GrazeCells of 0 or more and valid damage ('{Damage}').");
}
