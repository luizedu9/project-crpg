namespace Crpg.Core.Conditions;

/// <summary>
/// A status a unit can carry for some turns (Rulebook §7), e.g. Overheated. Behaviour comes only from its
/// <paramref name="Effects"/>, so new conditions are new data, not new code (unless they need a new effect type).
/// </summary>
/// <param name="Id">Identity; applying a condition the unit already has refreshes it instead of stacking.</param>
/// <param name="Name">UI name.</param>
/// <param name="Description">UI text (what it does).</param>
/// <param name="DurationTurns">
/// How many turns it lasts (Rulebook §7), counted on its clock (<see cref="ActiveCondition.Clock"/>); 0 = only the turn
/// in which it is gained (Thermal Tip).
/// </param>
/// <param name="Effects">What it changes while active.</param>
public sealed record ConditionDefinition(
    string Id, string Name, string Description, int DurationTurns, IReadOnlyList<ConditionEffect> Effects)
{
    /// <summary>Gaining it again adds a stack instead of refreshing it (Corruption).</summary>
    public bool Stacks { get; init; }

    /// <summary>It never counts down; it ends when the combat ends (Corruption).</summary>
    public bool UntilCombatEnds { get; init; }

    /// <summary>The condition it removes when gained (Heavy and Buoyant remove each other, Rulebook §7); null = none.</summary>
    public string? Cancels { get; init; }

    /// <summary>
    /// Its clock is always the bearer, whoever cast it (Levitated: "until the end of its next turn", Rulebook §7).
    /// </summary>
    public bool BearerClock { get; init; }
}
