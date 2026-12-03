namespace Crpg.Core.Abilities;

/// <summary>What an aid ability (<see cref="AbilitySource.Aid"/>) does to a Downed ally (Rulebook §3.3).</summary>
public enum AidKind
{
    /// <summary>Not an aid ability.</summary>
    None,

    /// <summary>Stops the ally's Bleeding countdown; it stays Downed at 0 HP.</summary>
    Stabilize,

    /// <summary>Uses a Vitality Salve from the user's own bag on the ally, which gets up.</summary>
    Administer,
}
