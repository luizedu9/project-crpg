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
}
