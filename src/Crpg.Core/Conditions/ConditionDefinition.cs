namespace Crpg.Core.Conditions;

/// <summary>
/// A status a unit can carry for some turns (PROJECT_SPEC §3.14), e.g. Overheated. Behaviour comes only from its
/// <paramref name="Effects"/>, so new conditions are new data, not new code (unless they need a new effect type).
/// </summary>
/// <param name="Id">Identity; applying a condition the unit already has refreshes it instead of stacking.</param>
/// <param name="Name">UI name.</param>
/// <param name="Description">UI text (what it does).</param>
/// <param name="DurationTurns">How many of the unit's own future turns it lasts (positive).</param>
/// <param name="Effects">What it changes while active.</param>
public sealed record ConditionDefinition(
    string Id, string Name, string Description, int DurationTurns, IReadOnlyList<ConditionEffect> Effects);
