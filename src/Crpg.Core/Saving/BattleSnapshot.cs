using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Saving;

/// <summary>
/// Everything a battle or exploration map changes, as plain data (PROJECT_SPEC §4.11): written by
/// <see cref="BattleEngine.Capture"/>, applied over a fresh engine of the same setup by <see cref="BattleEngine.Restore"/>.
/// Content is named by id (units, items, conditions); what never changes (the map, homes, patrol radii, definitions)
/// comes from the setup.
/// </summary>
/// <param name="Phase">The battle's phase.</param>
/// <param name="Round">The combat round (0 before any).</param>
/// <param name="Winner">The winning side once ended.</param>
/// <param name="Initiative">The full initiative order (defeated included).</param>
/// <param name="ActiveIndex">Index of the acting unit in <paramref name="Initiative"/>.</param>
/// <param name="Combatants">The units of the running combat (exploration).</param>
/// <param name="Scores">The running combat's initiative rolls.</param>
/// <param name="Trail">The leader's cells while exploring, oldest first.</param>
/// <param name="TrailLeader">The leader the trail belongs to.</param>
/// <param name="Drops">Drops not collected yet, in drop order.</param>
/// <param name="NextDropId">The id the next drop gets.</param>
/// <param name="Ground">Ground states (Rulebook §4.9).</param>
/// <param name="AreaEffects">Area effects (Rulebook §4.9).</param>
/// <param name="Units">Every unit in state order (placements, then objects as created).</param>
public sealed record BattleSnapshot(
    BattlePhase Phase,
    int Round,
    Faction? Winner,
    IReadOnlyList<string> Initiative,
    int ActiveIndex,
    IReadOnlyList<string> Combatants,
    IReadOnlyList<ScoreSnapshot> Scores,
    IReadOnlyList<GridPos> Trail,
    string? TrailLeader,
    IReadOnlyList<DropSnapshot> Drops,
    int NextDropId,
    IReadOnlyList<TerrainSnapshot<GroundState>> Ground,
    IReadOnlyList<TerrainSnapshot<AreaEffect>> AreaEffects,
    IReadOnlyList<UnitSnapshot> Units);

/// <summary>One initiative roll of the running combat.</summary>
public sealed record ScoreSnapshot(string Unit, int Total, int Finesse, Faction Faction, int Index);

/// <summary>A drop on the ground (Rulebook §8.6).</summary>
public sealed record DropSnapshot(int Id, GridPos Cell, string From, StackSnapshot Stack);

/// <summary>An item stack by item id.</summary>
public sealed record StackSnapshot(string Item, int Quantity);

/// <summary>An equipped stack.</summary>
public sealed record EquippedSnapshot(EquipmentSlot Slot, string Item, int Quantity);

/// <summary>One terrain entry: <paramref name="Rounds"/> round ends left, null = until removed.</summary>
public sealed record TerrainSnapshot<TKind>(GridPos Cell, TKind Kind, int? Rounds)
    where TKind : struct, Enum;

/// <summary>A condition on a unit (Rulebook §7), by condition id; <paramref name="Clock"/> is a unit id.</summary>
public sealed record ConditionSnapshot(string Id, int TurnsLeft, bool AppliedThisTurn, string Clock, int Stacks);

/// <summary>
/// An object raised during the battle (a wall, Rulebook §12.4): what is needed to build it again.
/// </summary>
public sealed record ObjectSnapshot(
    string ContentId,
    string Name,
    int MaxHp,
    int StartThermal,
    int? MeltThermal,
    int ThermalPerRound,
    GroundState? Leaves,
    bool LastsAfterCombat,
    IReadOnlyList<GridPos> Cells);

/// <summary>One unit's changing state; <paramref name="Object"/> is set only for objects raised during the battle.</summary>
public sealed record UnitSnapshot(
    string Id,
    GridPos Position,
    Facing Facing,
    int Hp,
    TurnResources Resources,
    bool HasReaction,
    ResourcePool Mana,
    ResourcePool Kinetic,
    ResourcePool Thermal,
    IReadOnlyList<ConditionSnapshot> Conditions,
    IReadOnlyList<StackSnapshot> Bag,
    IReadOnlyList<EquippedSnapshot> Equipment,
    int Gold,
    IReadOnlyDictionary<string, int> Stock,
    bool IsHidden,
    bool IsSneaking,
    int PatrolCountdown,
    bool IsDowned,
    bool IsUnconscious,
    int Bleeding,
    bool IsStabilized,
    ObjectSnapshot? Object = null,
    int Xp = 0);
