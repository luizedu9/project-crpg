using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Fixation (Rulebook §17): removes the chosen chemical states in the area; an enemy's crystallizes for
/// <see cref="Damage"/> + Might on a Hit; 1 Precipitate per 2 removed, at most <see cref="MaxPrecipitate"/>.
/// </summary>
[GlobalClass]
public partial class FixationEffectResource : SpellEffectResource
{
    /// <summary>Damage dice to an enemy that loses a state.</summary>
    [Export] public string Damage { get; set; } = "2d6";

    /// <summary>Most Precipitate gained.</summary>
    [Export] public int MaxPrecipitate { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => new FixationEffect(Dice(Damage), MaxPrecipitate);

    private Crpg.Core.Dice.DiceExpression Dice(string text) =>
        Crpg.Core.Dice.DiceExpression.TryParse(text, out var dice)
            ? dice
            : throw new InvalidOperationException($"Content error: {ResourcePath} has invalid dice '{text}'.");

}
