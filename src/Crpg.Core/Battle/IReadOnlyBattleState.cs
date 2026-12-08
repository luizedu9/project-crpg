using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Read-only view of a battle for UI and AI (PROJECT_SPEC §3.3).</summary>
public interface IReadOnlyBattleState
{
    /// <summary>The battle map.</summary>
    GridMap Map { get; }

    /// <summary>Rule numbers in effect.</summary>
    RulesConfig Rules { get; }

    /// <summary>The ground states now: water, ice, oil, burning (Rulebook §4.9).</summary>
    TerrainLayer<GroundState> Ground { get; }

    /// <summary>
    /// What defeated units dropped and nobody collected yet (Rulebook §8.6), in the order dropped; collected after the
    /// fight with <c>CollectDropCommand</c>.
    /// </summary>
    IReadOnlyList<Drop> Drops { get; }

    /// <summary>The area effects now: steam, Toxic Clouds, darkness, electrified cells, orbs (Rulebook §4.9).</summary>
    TerrainLayer<AreaEffect> AreaEffects { get; }

    /// <summary>The wet cells now (Rulebook §4.9), row by row.</summary>
    IReadOnlyList<GridPos> Water { get; }

    /// <summary>The map melee reach uses: <see cref="Map"/> without steam (Rulebook §4.9).</summary>
    GridMap MeleeMap { get; }

    /// <summary>The map an ability of <paramref name="delivery"/> sees through: melee ignores steam.</summary>
    GridMap MapFor(Delivery delivery);

    /// <summary>The map an ability's area and sight use: nothing blocks a sound spell (Rulebook §15).</summary>
    GridMap MapFor(AbilityDefinition ability);

    /// <summary>The map an ability's area spreads on: walls shelter, steam doesn't; nothing shelters from sound.</summary>
    GridMap AreaMapFor(AbilityDefinition ability);

    /// <summary>The steam cells now (block sight, Rulebook §4.9), row by row; <see cref="Map"/> already includes them.</summary>
    IReadOnlyList<GridPos> Steam { get; }

    /// <summary>Every unit in placement order, defeated ones included.</summary>
    IReadOnlyList<Unit> Units { get; }

    /// <summary>Present units (standing or Downed, Rulebook §3.3) in initiative order (empty before <c>Start()</c>).</summary>
    IReadOnlyList<UnitId> TurnOrder { get; }

    /// <summary>Current round, 1-based; 0 before <c>Start()</c>.</summary>
    int Round { get; }

    /// <summary>Lifecycle phase.</summary>
    BattlePhase Phase { get; }

    /// <summary>The unit whose turn it is; null unless <see cref="Phase"/> is InProgress.</summary>
    UnitId? ActiveUnit { get; }

    /// <summary>The winning faction once <see cref="Phase"/> is Ended.</summary>
    Faction? Winner { get; }

    /// <summary>The unit with <paramref name="id"/>; throws if unknown.</summary>
    Unit GetUnit(UnitId id);

    /// <summary>The unit with <paramref name="id"/>, or null.</summary>
    Unit? FindUnit(UnitId id);

    /// <summary>The unit occupying <paramref name="cell"/> (standing, Downed or Unconscious, Rulebook §3.3), or null.</summary>
    Unit? UnitAt(GridPos cell);

    /// <summary>Whether <paramref name="cell"/> is wet (Rulebook §4.9).</summary>
    bool IsWet(GridPos cell);

    /// <summary>Whether <paramref name="cell"/> is dark: darkness not lit by a burning cell within 1 (Rulebook §4.9).</summary>
    bool IsDark(GridPos cell);

    /// <summary>A plain battle or an exploration encounter (PROJECT_SPEC §4.7).</summary>
    BattleMode Mode { get; }

    /// <summary>
    /// A campaign map (Rulebook §18): clearing it doesn't end it; only the party's defeat does.
    /// </summary>
    bool Campaign { get; }

    /// <summary>
    /// Whether the unit fights now: always in a battle; in exploration only the units of the running combat
    /// (Rulebook §18).
    /// </summary>
    bool IsCombatant(UnitId id);
}
