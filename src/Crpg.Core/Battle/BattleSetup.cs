using Crpg.Core.Abilities;
using Crpg.Core.Grid;

namespace Crpg.Core.Battle;

/// <summary>Everything needed to create a battle. Placement order is the final initiative tie-break.</summary>
/// <param name="Map">The battle map.</param>
/// <param name="Units">Units in placement order.</param>
/// <param name="Rules">Rule numbers; null means <see cref="RulesConfig.Default"/>.</param>
/// <param name="Water">Cells that start wet (MAGIC_SPEC §7.29); each must be walkable. Null means none.</param>
/// <param name="Mode">A plain battle, or exploration with combats (EXPLORATION_SPEC §1.1).</param>
public sealed record BattleSetup(
    GridMap Map,
    IReadOnlyList<UnitPlacement> Units,
    RulesConfig? Rules = null,
    IReadOnlyList<GridPos>? Water = null,
    BattleMode Mode = BattleMode.Battle);
