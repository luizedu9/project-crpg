using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;

namespace Crpg.Core.Battle;

/// <summary>Everything needed to create a battle. Placement order is the final initiative tie-break.</summary>
/// <param name="Map">The battle map.</param>
/// <param name="Units">Units in placement order.</param>
/// <param name="Rules">Rule numbers; null means <see cref="RulesConfig.Default"/>.</param>
/// <param name="Water">Cells that start wet (Rulebook §4.9); each must be walkable. Null means none.</param>
/// <param name="Ground">Other ground states the map starts with (oil, ice…; Rulebook §4.9); each cell walkable. Null means none.</param>
/// <param name="AreaEffects">Steam, Toxic Clouds or darkness the battle starts with (Rulebook §4.9). Null means none.</param>
/// <param name="Mode">A plain battle, or exploration with combats (PROJECT_SPEC §4.7).</param>
/// <param name="Campaign">
/// A campaign map (Rulebook §18): the last enemy falling ends that combat like any other and the party explores on; only
/// the party's defeat ends it. Exploration encounters only.
/// </param>
public sealed record BattleSetup(
    GridMap Map,
    IReadOnlyList<UnitPlacement> Units,
    RulesConfig? Rules = null,
    IReadOnlyList<GridPos>? Water = null,
    BattleMode Mode = BattleMode.Battle,
    IReadOnlyList<(GridPos Cell, GroundState State)>? Ground = null,
    IReadOnlyList<(GridPos Cell, AreaEffect Effect)>? AreaEffects = null,
    bool Campaign = false)
{
    /// <summary>
    /// The level every hero starts the battle at (Rulebook §3.4: the level's XP, its HP and Mana, the spells of its tiers);
    /// 1 by default. A test bed for tiered spells: a saved game's own levels replace it.
    /// </summary>
    public int HeroLevel { get; init; } = 1;
}
