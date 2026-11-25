using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Read-only view of a battle for UI and AI (spec §6.3).</summary>
public interface IReadOnlyBattleState
{
    /// <summary>The battle map.</summary>
    GridMap Map { get; }

    /// <summary>Rule numbers in effect.</summary>
    RulesConfig Rules { get; }

    /// <summary>The wet cells now (MAGIC_SPEC §7.29), row by row.</summary>
    IReadOnlyList<GridPos> Water { get; }

    /// <summary>The map melee reach uses: <see cref="Map"/> without the steam (MAGIC_SPEC §7.29).</summary>
    GridMap MeleeMap { get; }

    /// <summary>The map an ability of <paramref name="delivery"/> sees through: melee ignores steam.</summary>
    GridMap MapFor(Delivery delivery);

    /// <summary>The steam cells now (block sight, MAGIC_SPEC §7.29), row by row; <see cref="Map"/> already includes them.</summary>
    IReadOnlyList<GridPos> Steam { get; }

    /// <summary>Every unit in placement order, defeated ones included.</summary>
    IReadOnlyList<Unit> Units { get; }

    /// <summary>Living units in initiative order (empty before <c>Start()</c>).</summary>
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

    /// <summary>The living unit on <paramref name="cell"/>, or null.</summary>
    Unit? UnitAt(GridPos cell);

    /// <summary>Whether <paramref name="cell"/> is wet (MAGIC_SPEC §7.29).</summary>
    bool IsWet(GridPos cell);

    /// <summary>A plain battle or an exploration encounter (EXPLORATION_SPEC §1.1).</summary>
    BattleMode Mode { get; }

    /// <summary>
    /// Whether the unit fights now: always in a battle; in exploration only the units of the running combat
    /// (EXPLORATION_SPEC §1.4).
    /// </summary>
    bool IsCombatant(UnitId id);
}
