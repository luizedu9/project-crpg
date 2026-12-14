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
/// in which it is gained (Frost Tip).
/// </param>
/// <param name="Effects">What it changes while active.</param>
public sealed record ConditionDefinition(
    string Id, string Name, string Description, int DurationTurns, IReadOnlyList<ConditionEffect> Effects)
{
    /// <summary>Gaining it again adds a stack and refreshes it (Corruption, Capacitor).</summary>
    public bool Stacks { get; init; }

    /// <summary>The most stacks it can hold (Capacitor: 3); 0 = no limit.</summary>
    public int MaxStacks { get; init; }

    /// <summary>It never counts down; it ends when the combat ends (Corruption).</summary>
    public bool UntilCombatEnds { get; init; }

    /// <summary>The condition it removes when gained (no catalog condition uses it now); null = none.</summary>
    public string? Cancels { get; init; }

    /// <summary>
    /// Another condition's id it also counts as for <c>Unit.HasCondition</c> (no catalog condition uses it now); null =
    /// none.
    /// </summary>
    public string? CountsAs { get; init; }

    /// <summary>
    /// Its clock is always the bearer, whoever cast it (Levitated: "until the end of its next turn", Rulebook §7).
    /// </summary>
    public bool BearerClock { get; init; }

    /// <summary>
    /// Its clock is always the unit that gave it, whatever the side (Levitated: "until the end of its caster's next turn",
    /// Rulebook §7, §11); without a source, the bearer.
    /// </summary>
    public bool CasterClock { get; init; }

    /// <summary>
    /// It ends when its bearer's next turn starts, before anything else in that turn (Braced: "until the start of its next
    /// turn", Rulebook §7).
    /// </summary>
    public bool EndsAtTurnStart { get; init; }

    /// <summary>
    /// A chemical state (Rulebook §9.8): Poisoned, Corroded, Radiated; Fixation and Chain Reaction read them.
    /// </summary>
    public bool Chemical { get; init; }

    /// <summary>A beneficial condition (Rulebook §7): Hardened, Braced, Veiled…; Alkahest ends them (§16).</summary>
    public bool Beneficial { get; init; }
}
