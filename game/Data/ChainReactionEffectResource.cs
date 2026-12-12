using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Chain Reaction (Rulebook §17): <see cref="PerState"/> more damage per chemical state on each enemy, at most
/// <see cref="MaxBonus"/>; then the area's chemical states are consumed.
/// </summary>
[GlobalClass]
public partial class ChainReactionEffectResource : SpellEffectResource
{
    /// <summary>Extra dice per chemical state.</summary>
    [Export] public string PerState { get; set; } = "1d6";

    /// <summary>Most states counted per enemy.</summary>
    [Export] public int MaxBonus { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => new ChainReactionEffect(Dice(PerState), MaxBonus);

    private Crpg.Core.Dice.DiceExpression Dice(string text) =>
        Crpg.Core.Dice.DiceExpression.TryParse(text, out var dice)
            ? dice
            : throw new InvalidOperationException($"Content error: {ResourcePath} has invalid dice '{text}'.");

}
