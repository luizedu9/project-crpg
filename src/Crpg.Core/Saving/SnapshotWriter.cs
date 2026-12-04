using Crpg.Core.Battle;
using Crpg.Core.Units;

namespace Crpg.Core.Saving;

/// <summary>Reads a <see cref="BattleState"/> into a <see cref="BattleSnapshot"/> (PROJECT_SPEC §4.11).</summary>
internal static class SnapshotWriter
{
    /// <summary>The state as plain data; throws while a command waits on a reaction or a spell resolves.</summary>
    internal static BattleSnapshot Capture(BattleState state)
    {
        if (state.Pending is not null || state.PendingGroup is not null || state.ThermalOverflow is not null)
        {
            throw new InvalidOperationException("A battle can't be saved while a command is under way.");
        }

        return new BattleSnapshot(
            state.Phase,
            state.Round,
            state.Winner,
            state.Initiative.Select(id => id.Value).ToList(),
            state.ActiveIndex,
            state.Combatants.Select(id => id.Value).Order(StringComparer.Ordinal).ToList(),
            state.Scores.Values.OrderBy(s => s.Index)
                .Select(s => new ScoreSnapshot(s.Unit.Value, s.Total, s.Finesse, s.Faction, s.Index)).ToList(),
            [.. state.Trail],
            state.TrailLeader?.Value,
            state.Drops.Select(d => new DropSnapshot(d.Id, d.Cell, d.From.Value, Stack(d.Stack))).ToList(),
            state.NextDropId,
            state.Ground.Entries.Select(e => new TerrainSnapshot<Terrain.GroundState>(e.Cell, e.Kind, e.Rounds)).ToList(),
            state.AreaEffects.Entries.Select(e => new TerrainSnapshot<Terrain.AreaEffect>(e.Cell, e.Kind, e.Rounds))
                .ToList(),
            state.Units.Select(Unit).ToList());
    }

    private static UnitSnapshot Unit(Unit unit) => new(
        unit.Id.Value,
        unit.Position,
        unit.Facing,
        unit.Hp,
        unit.Resources,
        unit.HasReaction,
        unit.Mana,
        unit.Kinetic,
        unit.Thermal,
        unit.Conditions.Select(c => new ConditionSnapshot(
            c.Definition.Id, c.TurnsLeft, c.AppliedThisTurn, c.Clock.Value, c.Stacks)).ToList(),
        unit.Inventory.Bag.Select(Stack).ToList(),
        unit.Inventory.Equipment.OrderBy(e => e.Key)
            .Select(e => new EquippedSnapshot(e.Key, e.Value.Id, e.Value.Quantity)).ToList(),
        unit.Inventory.Gold,
        unit.Stock.ToDictionary(s => s.Key, s => s.Value),
        unit.IsHidden,
        unit.IsSneaking,
        unit.PatrolCountdown,
        unit.IsDowned,
        unit.IsUnconscious,
        unit.Bleeding,
        unit.IsStabilized,
        unit.Definition.BattleObject is { } o
            ? new ObjectSnapshot(unit.Definition.Id, unit.Definition.Name, unit.Definition.MaxHp, o.StartThermal,
                o.MeltThermal, o.ThermalPerRound, o.Leaves, o.LastsAfterCombat, [.. unit.Cells])
            : null,
        unit.Xp);

    private static StackSnapshot Stack(Items.ItemStack stack) => new(stack.Id, stack.Quantity);
}
