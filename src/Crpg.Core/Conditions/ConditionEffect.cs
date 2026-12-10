namespace Crpg.Core.Conditions;

/// <summary>One thing a condition changes while active. Rules ask <see cref="ConditionRules"/>, never a specific condition.</summary>
public abstract record ConditionEffect
{
    /// <summary>
    /// The effect with its dice <paramref name="steps"/> sizes bigger (the giver's level, Rulebook §3.4). An effect with
    /// dice overrides it; the rest are returned unchanged.
    /// </summary>
    public virtual ConditionEffect WithDiceSteps(int steps, int sidesPerStep) => this;
}
