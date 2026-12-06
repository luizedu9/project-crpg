namespace Crpg.Core.Abilities;

/// <summary>What an ability spends from the unit's turn (PROJECT_SPEC §4.2, Rulebook §5.2).</summary>
public enum AbilityCost
{
    /// <summary>
    /// Action tokens: the ability's own <see cref="AbilityDefinition.Tokens"/> (<c>Unit.TokenCost</c>).
    /// </summary>
    Tokens = 0,

    /// <summary>
    /// The unit's one reaction (Rulebook §6.1): a reaction spell is never cast with a command; it is offered when its
    /// trigger happens.
    /// </summary>
    Reaction = 2,
}
