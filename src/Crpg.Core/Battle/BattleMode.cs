namespace Crpg.Core.Battle;

/// <summary>How an encounter plays (EXPLORATION_SPEC §1.1).</summary>
public enum BattleMode
{
    /// <summary>Everyone fights from <c>Start()</c>; one combat, then the end.</summary>
    Battle,

    /// <summary>The party explores until enemies see it; combats come and go until one side is gone.</summary>
    Exploration,
}
