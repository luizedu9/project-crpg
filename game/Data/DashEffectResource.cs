using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Dash Strike effect content (Rulebook §10): how far the caster dashes before its weapon blow, and the bonus die after a
/// long dash.
/// </summary>
[GlobalClass]
public partial class DashEffectResource : SpellEffectResource
{
    /// <summary>Most cells dashed (4).</summary>
    [Export] public int Cells { get; set; } = 4;

    /// <summary>The blow's bonus die after a long dash, e.g. <c>1d6</c>.</summary>
    [Export] public string Bonus { get; set; } = "1d6";

    /// <summary>Cells dashed from which the bonus applies (2).</summary>
    [Export] public int BonusFrom { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Cells > 0 && BonusFrom >= 0 && DiceExpression.TryParse(Bonus, out var dice)
            ? new DashEffect(Cells, dice, BonusFrom)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs positive Cells, a BonusFrom of 0 or more and a valid Bonus ('{Bonus}').");
}
