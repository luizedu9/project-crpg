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
/// <param name="FireLines">Flame Lines still burning (Rulebook §12); null in older saves.</param>
/// <param name="ElectricFields">Electrify's fields still on the board (Rulebook §14); null in older saves.</param>
/// <param name="Orbs">Ball Lightning orbs still on the board (Rulebook §14); null in older saves.</param>
/// <param name="Wells">Gravity Well cells and their centres (Rulebook §11); null in older saves.</param>
/// <param name="Tailwinds">Slipstream cells and their side (Rulebook §13); null in older saves.</param>
/// <param name="WeatherCentres">Weather zone cells and their zone's centre (Rulebook §13); null in older saves.</param>
/// <param name="Warps">Warp Field cells and their side (Rulebook §11); null in older saves.</param>
/// <param name="Orbits">Orbit Lock's links (Rulebook §11), oldest first; null in older saves.</param>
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
    IReadOnlyList<UnitSnapshot> Units,
    IReadOnlyList<FireLineSnapshot>? FireLines = null,
    IReadOnlyList<ElectricFieldSnapshot>? ElectricFields = null,
    IReadOnlyList<OrbSnapshot>? Orbs = null,
    IReadOnlyList<WellSnapshot>? Wells = null,
    IReadOnlyList<TailwindSnapshot>? Tailwinds = null,
    IReadOnlyList<WeatherCentreSnapshot>? WeatherCentres = null,
    IReadOnlyList<TailwindSnapshot>? Warps = null,
    IReadOnlyList<OrbitSnapshot>? Orbits = null);

/// <summary>
/// An Electrify (Rulebook §14): its number, its damage (dice text), its electrified cells, and the units it already shocked.
/// </summary>
public sealed record ElectricFieldSnapshot(
    int Field, string Damage, IReadOnlyList<GridPos> Cells, IReadOnlyList<string> Shocked);

/// <summary>A Ball Lightning orb (Rulebook §14): its cell, its caster and the spell it came from.</summary>
public sealed record OrbSnapshot(GridPos Cell, string Caster, string Spell);

/// <summary>A Gravity Well cell (Rulebook §11) and the centre it draws toward.</summary>
public sealed record WellSnapshot(GridPos Cell, GridPos Center);

/// <summary>A Slipstream cell (Rulebook §13) and the side whose tailwind it is.</summary>
public sealed record TailwindSnapshot(GridPos Cell, Faction Side);

/// <summary>
/// An Orbit Lock link (Rulebook §11): its two units, its caster, its damage (dice text), the cells it draws at each round
/// end, the condition meeting gives, and the round ends left.
/// </summary>
public sealed record OrbitSnapshot(
    string First, string Second, string Caster, string Damage, int RoundCells, string Condition, int RoundsLeft);

/// <summary>A weather zone cell (Rulebook §13): its zone and that zone's centre.</summary>
public sealed record WeatherCentreSnapshot(GridPos Cell, AreaEffect Zone, GridPos Centre);

/// <summary>
/// A Flame Line (Rulebook §12): its number, how often it may burn a unit, its burning cells, and the burns so far by unit id.
/// </summary>
public sealed record FireLineSnapshot(
    int Line, int MaxBurns, IReadOnlyList<GridPos> Cells, IReadOnlyDictionary<string, int> Burns);

/// <summary>One initiative roll of the running combat.</summary>
public sealed record ScoreSnapshot(string Unit, int Total, int Finesse, Faction Faction, int Index);

/// <summary>A drop on the ground (Rulebook §8.6).</summary>
public sealed record DropSnapshot(int Id, GridPos Cell, string From, StackSnapshot Stack);

/// <summary>An item stack by item id.</summary>
public sealed record StackSnapshot(string Item, int Quantity);

/// <summary>An equipped stack.</summary>
public sealed record EquippedSnapshot(EquipmentSlot Slot, string Item, int Quantity);

/// <summary>
/// One terrain entry: <paramref name="Rounds"/> round ends left, null = until removed; <paramref name="DiceSteps"/> its
/// maker's dice steps (Rulebook §3.4; 0 in older saves).
/// </summary>
public sealed record TerrainSnapshot<TKind>(GridPos Cell, TKind Kind, int? Rounds, int DiceSteps = 0)
    where TKind : struct, Enum;

/// <summary>
/// A condition on a unit (Rulebook §7), by condition id; <paramref name="Clock"/> is a unit id; <paramref name="SourceMight"/>
/// the giver's Might (Radiated; 0 in older saves); <paramref name="DiceSteps"/> the giver's dice steps (Rulebook §3.4; 0 in
/// older saves).
/// </summary>
public sealed record ConditionSnapshot(
    string Id, int TurnsLeft, bool AppliedThisTurn, string Clock, int Stacks, int SourceMight = 0, int DiceSteps = 0);

/// <summary>
/// An object raised during the battle (a wall, Rulebook §12): what is needed to build it again.
/// </summary>
public sealed record ObjectSnapshot(
    string ContentId,
    string Name,
    int MaxHp,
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
    ResourcePool Heat,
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
    int Xp = 0,
    IReadOnlyList<ResourcePool>? Components = null,
    PoolKind BoostedComponent = PoolKind.Precipitate,
    bool GodMode = false);
