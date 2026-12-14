namespace Crpg.Core.Conditions;

/// <summary>
/// Capacitor (Rulebook §7, §14): the next Electric damage the bearer deals — a spell cast (each unit it hits, not Arc
/// Discharge's jumps), Jolt, or a Ball Lightning strike — adds <paramref name="PerStack"/> per stack, then the condition
/// ends (<c>Magic/Capacitor</c>).
/// </summary>
public sealed record StoredCharge(Dice.DiceExpression PerStack) : ConditionEffect
{
    /// <inheritdoc/>
    public override ConditionEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { PerStack = PerStack.Stepped(steps, sidesPerStep) };
}
