using Crpg.Core.Battle;
using Crpg.Core.Units;

namespace Crpg.Core.Saving;

/// <summary>Reads a <see cref="BattleState"/> into a <see cref="BattleSnapshot"/> (PROJECT_SPEC §4.11).</summary>
internal static class SnapshotWriter
{
    /// <summary>The state as plain data; throws while a command waits on a reaction or a spell resolves.</summary>
    internal static BattleSnapshot Capture(BattleState state)
    {
        if (state.Pending is not null || state.PendingGroup is not null)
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
            state.Ground.Entries.Select(e => new TerrainSnapshot<Terrain.GroundState>(e.Cell, e.Kind, e.Rounds, e.DiceSteps)).ToList(),
            state.AreaEffects.Entries.Select(e => new TerrainSnapshot<Terrain.AreaEffect>(e.Cell, e.Kind, e.Rounds, e.DiceSteps))
                .ToList(),
            state.Units.Select(Unit).ToList(),
            state.FireLines.GroupBy(f => f.Value).OrderBy(g => g.Key.Line)
                .Select(g => new FireLineSnapshot(
                    g.Key.Line,
                    g.Key.MaxBurns,
                    g.Select(f => f.Key).OrderBy(c => c.Y).ThenBy(c => c.X).ToList(),
                    state.LineBurns.Where(b => b.Key.Line == g.Key.Line)
                        .ToDictionary(b => b.Key.Unit.Value, b => b.Value)))
                .ToList(),
            state.ElectricFields.GroupBy(f => f.Value.Field).OrderBy(g => g.Key)
                .Select(g => new ElectricFieldSnapshot(
                    g.Key,
                    g.First().Value.Damage.ToString(),
                    g.Select(f => f.Key).OrderBy(c => c.Y).ThenBy(c => c.X).ToList(),
                    state.FieldShocks.Where(s => s.Field == g.Key).Select(s => s.Unit.Value)
                        .Order(StringComparer.Ordinal).ToList()))
                .ToList(),
            state.Orbs.OrderBy(o => o.Key.Y).ThenBy(o => o.Key.X)
                .Select(o => new OrbSnapshot(o.Key, o.Value.Caster.Value, o.Value.Spell.Value))
                .ToList(),
            state.Wells.OrderBy(w => w.Key.Y).ThenBy(w => w.Key.X)
                .Select(w => new WellSnapshot(w.Key, w.Value))
                .ToList(),
            state.Tailwinds.OrderBy(t => t.Key.Y).ThenBy(t => t.Key.X)
                .Select(t => new TailwindSnapshot(t.Key, t.Value))
                .ToList(),
            state.WeatherCentres.OrderBy(w => w.Key.Zone).ThenBy(w => w.Key.Cell.Y).ThenBy(w => w.Key.Cell.X)
                .Select(w => new WeatherCentreSnapshot(w.Key.Cell, w.Key.Zone, w.Value))
                .ToList(),
            state.Warps.OrderBy(t => t.Key.Y).ThenBy(t => t.Key.X)
                .Select(t => new TailwindSnapshot(t.Key, t.Value))
                .ToList(),
            state.Orbits.Select(o => new OrbitSnapshot(
                    o.First.Value, o.Second.Value, o.Caster.Value, o.Damage.ToString(), o.RoundCells, o.Condition,
                    o.RoundsLeft))
                .ToList());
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
        unit.Heat,
        unit.Conditions.Select(c => new ConditionSnapshot(
            c.Definition.Id, c.TurnsLeft, c.AppliedThisTurn, c.Clock.Value, c.Stacks, c.SourceMight, c.DiceSteps)).ToList(),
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
            ? new ObjectSnapshot(
                unit.Definition.Id, unit.Definition.Name, unit.Definition.MaxHp, o.Leaves, o.LastsAfterCombat,
                [.. unit.Cells])
            : null,
        unit.Xp,
        [.. Units.Unit.Components.Select(unit.Pool)],
        unit.BoostedComponent,
        unit.GodMode);

    private static StackSnapshot Stack(Items.ItemStack stack) => new(stack.Id, stack.Quantity);
}
