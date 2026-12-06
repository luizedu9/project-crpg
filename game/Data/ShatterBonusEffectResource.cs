using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Shatter bonus content (Crush, Rulebook §11): listed before the damage, a target holding <see cref="Condition"/> takes
/// <see cref="Bonus"/> more and loses it.
/// </summary>
[GlobalClass]
public partial class ShatterBonusEffectResource : SpellEffectResource
{
    /// <summary>The extra dice (<c>1d6</c>).</summary>
    [Export] public string Bonus { get; set; } = "1d6";

    /// <summary>The condition that shatters (<c>frostbite</c>).</summary>
    [Export] public string Condition { get; set; } = "frostbite";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Condition.Length > 0 && DiceExpression.TryParse(Bonus, out var bonus)
            ? new ShatterBonusEffect(bonus, Condition)
            : throw new InvalidOperationException($"Content error: {ResourcePath} needs bonus dice and a condition.");
}
