namespace Crpg.Core.Units;

/// <summary>Side a unit fights for. Declaration order is the initiative tie-break (Player first, Rulebook §5).</summary>
public enum Faction
{
    /// <summary>Controlled by the player.</summary>
    Player,

    /// <summary>Controlled by the AI.</summary>
    Enemy,

    /// <summary>
    /// Nobody's side: objects (a Cryo Barrier). Any unit may target them; they take no turns and don't count for
    /// victory.
    /// </summary>
    Neutral,
}
