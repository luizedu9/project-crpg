namespace Crpg.Core.Battle.Commands;

/// <summary>What a <see cref="CheatCommand"/> does (debug and testing only, PROJECT_SPEC §4.12).</summary>
public enum CheatKind
{
    /// <summary>Sets a hero's level (its XP becomes the level's threshold; HP and Mana follow).</summary>
    Level,

    /// <summary>Adds XP to a hero (levels follow).</summary>
    Xp,

    /// <summary>Heals (null amount = to full); a Downed or Unconscious hero gets up.</summary>
    Heal,

    /// <summary>Deals plain damage, no roll and no Resistance.</summary>
    Damage,

    /// <summary>Takes the unit to 0 HP (a hero goes Downed; anything else is defeated).</summary>
    Kill,

    /// <summary>Defeats every living enemy on the map.</summary>
    KillEnemies,

    /// <summary>Sets one pool (null amount = to its maximum).</summary>
    Pool,

    /// <summary>Fills every pool the unit has.</summary>
    FillPools,

    /// <summary>Sets the action tokens of the unit acting now (null amount = the turn's count).</summary>
    Tokens,

    /// <summary>Gives the reaction back.</summary>
    Reaction,

    /// <summary>Adds gold (negative takes, never below 0).</summary>
    Gold,

    /// <summary>Puts an item in the bag.</summary>
    Item,

    /// <summary>Gives a condition (its own duration).</summary>
    Condition,

    /// <summary>Removes every condition.</summary>
    Cleanse,

    /// <summary>Moves the unit to a free walkable cell at once.</summary>
    Teleport,

    /// <summary>Full HP (gets up), every pool full, tokens (on its turn), reaction, no conditions.</summary>
    Restore,

    /// <summary>
    /// Takes the unit out of play for the rest of the map: 0 HP, not Downed or Unconscious, no drops or XP (to test with
    /// fewer heroes).
    /// </summary>
    Remove,

    /// <summary>
    /// Toggles god mode (<see cref="Units.Unit.GodMode"/>): no tokens, no pools or HP spent, a spell any number of times
    /// a turn. Turning it on fills every pool (and the tokens, on its turn), so every cost is affordable.
    /// </summary>
    God,
}
