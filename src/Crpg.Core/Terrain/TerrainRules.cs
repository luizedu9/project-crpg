using Crpg.Core.Dice;

namespace Crpg.Core.Terrain;

/// <summary>Terrain rule numbers (Rulebook §4.3, §4.9); part of <c>RulesConfig.Terrain</c>.</summary>
public sealed record TerrainRules
{
    /// <summary>The Rulebook's numbers.</summary>
    public static TerrainRules Default { get; } = new();

    /// <summary>Round ends steam lasts: formed in round 3, it clears at the end of round 4.</summary>
    public int SteamRounds { get; init; } = 2;

    /// <summary>Round ends a Toxic Cloud lasts (Toxic Cloud, Rulebook §16).</summary>
    public int ToxicCloudRounds { get; init; } = 3;

    /// <summary>Round ends darkness lasts (Shroud, Rulebook §15).</summary>
    public int DarknessRounds { get; init; } = 3;

    /// <summary>Round ends ice lasts before it thaws back to water.</summary>
    public int IceRounds { get; init; } = 2;

    /// <summary>Round ends a cell burns.</summary>
    public int BurningRounds { get; init; } = 2;

    /// <summary>Round ends an electrified cell lasts: until the end of the next round (Electrify, Rulebook §14).</summary>
    public int ElectrifiedRounds { get; init; } = 2;

    /// <summary>Fire damage for entering or starting a turn on a burning cell (no Might).</summary>
    public DiceExpression BurningDamage { get; init; } = new(1, 4);

    /// <summary>Physical damage a Tempest deals each unit inside at each round end (no roll, no Might; Rulebook §13).</summary>
    public DiceExpression TempestDamage { get; init; } = new(1, 6);

    /// <summary>Entering Press's heavy ground costs this many times the step's cost (Rulebook §11).</summary>
    public int HeavyGroundCostMultiplier { get; init; } = 2;

    /// <summary>A burning cell lights darkness within this distance (Rulebook §4.9).</summary>
    public int BurningLightRadius { get; init; } = 1;
}
