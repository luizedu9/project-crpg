using Crpg.Core.Battle;
using Crpg.Core.Conditions;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Saving;

/// <summary>
/// Applies a <see cref="BattleSnapshot"/> over a fresh <see cref="BattleState"/> of the same setup (PROJECT_SPEC §4.11).
/// </summary>
internal static class SnapshotReader
{
    /// <summary>
    /// Puts the snapshot's state in <paramref name="state"/>: raised objects are built again, every saved unit takes its
    /// saved values (a setup unit missing from the snapshot keeps its start). Throws <see cref="InvalidDataException"/>
    /// for a unit, item or condition the content no longer has.
    /// </summary>
    internal static void Apply(BattleState state, BattleSnapshot snapshot, Func<string, ItemDefinition?> items)
    {
        ItemStack Stack(string id, int quantity) =>
            new(items(id) ?? throw new InvalidDataException($"Saved item '{id}' is not in the content."), quantity);

        foreach (var saved in snapshot.Units)
        {
            var id = new UnitId(saved.Id);
            var unit = state.FindUnit(id);
            if (unit is null && saved.Object is { } o)
            {
                var definition = WallRaiser.ObjectDefinition(o.ContentId, o.Name, o.MaxHp,
                    new BattleObject
                    {
                        Leaves = o.Leaves,
                        LastsAfterCombat = o.LastsAfterCombat,
                    });
                unit = new Unit(id, definition, Faction.Neutral, o.Cells[0], state.Rules, o.Cells);
                state.AddObject(unit);
            }

            if (unit is null)
            {
                throw new InvalidDataException($"Saved unit '{saved.Id}' is not on this map.");
            }

            unit.Position = saved.Position;
            unit.Facing = saved.Facing;
            unit.Hp = saved.Hp;
            unit.Resources = saved.Resources;
            unit.HasReaction = saved.HasReaction;
            unit.SetPool(PoolKind.Mana, saved.Mana);
            unit.SetPool(PoolKind.Kinetic, saved.Kinetic);
            if (saved.Heat.Max > 0)
            {
                unit.SetPool(PoolKind.Heat, saved.Heat); // a save from before Heat (Rulebook §9.5) keeps the fresh pool
            }
            unit.Restore(saved.Conditions.Select(c => Condition(state, c)), saved.Stock);
            unit.BoostedComponent = saved.BoostedComponent;
            unit.Inventory.Restore(
                saved.Bag.Select(s => Stack(s.Item, s.Quantity)),
                saved.Equipment.Select(e => KeyValuePair.Create(e.Slot, Stack(e.Item, e.Quantity))),
                saved.Gold);
            unit.RefreshGear();
            if (saved.Components is { Count: 3 } components) // a save from before components (Rulebook §9.8) keeps them full
            {
                for (var i = 0; i < 3; i++)
                {
                    unit.SetPool(Unit.Components[i], unit.Pool(Unit.Components[i]).WithValue(components[i].Value));
                }
            }

            unit.IsHidden = saved.IsHidden;
            unit.IsSneaking = saved.IsSneaking;
            unit.GodMode = saved.GodMode;
            unit.PatrolCountdown = saved.PatrolCountdown;
            unit.IsDowned = saved.IsDowned;
            unit.IsUnconscious = saved.IsUnconscious;
            unit.Bleeding = saved.Bleeding;
            unit.IsStabilized = saved.IsStabilized;
            unit.Xp = saved.Xp;
            unit.SetPool(PoolKind.Mana, ResourcePool.Create(0, unit.MaxMana, saved.Mana.Value)); // grows with level (§3.4)
        }

        state.Ground.Reset();
        foreach (var entry in snapshot.Ground)
        {
            state.Ground.Add(entry.Cell, entry.Kind, entry.Rounds);
            state.Ground.RestoreDiceSteps(entry.Cell, entry.Kind, entry.DiceSteps);
        }

        state.AreaEffects.Reset();
        foreach (var entry in snapshot.AreaEffects)
        {
            state.AreaEffects.Add(entry.Cell, entry.Kind, entry.Rounds);
            state.AreaEffects.RestoreDiceSteps(entry.Cell, entry.Kind, entry.DiceSteps);
        }

        state.RestoreDrops(
            snapshot.Drops.Select(d => new Drop(d.Id, d.Cell, new UnitId(d.From), Stack(d.Stack.Item, d.Stack.Quantity))),
            snapshot.NextDropId);
        state.SetInitiative(snapshot.Initiative.Select(Known(state)).ToList());
        state.ActiveIndex = snapshot.ActiveIndex;
        state.Round = snapshot.Round;
        state.Phase = snapshot.Phase;
        state.Winner = snapshot.Winner;
        state.SetCombatants(snapshot.Combatants.Select(Known(state)));
        state.FireLines.Clear();
        state.LineBurns.Clear();
        foreach (var line in snapshot.FireLines ?? [])
        {
            foreach (var cell in line.Cells)
            {
                state.FireLines[cell] = (line.Line, line.MaxBurns);
            }

            foreach (var (unit, count) in line.Burns)
            {
                state.LineBurns[(line.Line, new UnitId(unit))] = count;
            }

            state.NextFireLine = Math.Max(state.NextFireLine, line.Line + 1);
        }

        state.ElectricFields.Clear();
        state.FieldShocks.Clear();
        foreach (var field in snapshot.ElectricFields ?? [])
        {
            var damage = Dice.DiceExpression.Parse(field.Damage);
            foreach (var cell in field.Cells)
            {
                state.ElectricFields[cell] = (field.Field, damage);
            }

            foreach (var unit in field.Shocked)
            {
                state.FieldShocks.Add((field.Field, new UnitId(unit)));
            }

            state.NextField = Math.Max(state.NextField, field.Field + 1);
        }

        state.Orbs.Clear();
        foreach (var orb in snapshot.Orbs ?? [])
        {
            state.Orbs[orb.Cell] = (new UnitId(orb.Caster), new Abilities.AbilityId(orb.Spell));
        }

        state.Wells.Clear();
        foreach (var well in snapshot.Wells ?? [])
        {
            state.Wells[well.Cell] = well.Center;
        }

        state.Tailwinds.Clear();
        foreach (var tailwind in snapshot.Tailwinds ?? [])
        {
            state.Tailwinds[tailwind.Cell] = tailwind.Side;
        }

        state.WeatherCentres.Clear();
        foreach (var weather in snapshot.WeatherCentres ?? [])
        {
            state.WeatherCentres[(weather.Cell, weather.Zone)] = weather.Centre;
        }

        state.Warps.Clear();
        foreach (var warp in snapshot.Warps ?? [])
        {
            state.Warps[warp.Cell] = warp.Side;
        }

        state.Orbits.Clear();
        foreach (var orbit in snapshot.Orbits ?? [])
        {
            state.Orbits.Add(new Magic.OrbitLink(
                new UnitId(orbit.First), new UnitId(orbit.Second), new UnitId(orbit.Caster),
                Dice.DiceExpression.Parse(orbit.Damage), orbit.RoundCells, orbit.Condition, orbit.RoundsLeft));
        }

        state.Scores.Clear();
        foreach (var s in snapshot.Scores)
        {
            var unit = Known(state)(s.Unit);
            state.Scores[unit] = new InitiativeScore(unit, s.Total, s.Finesse, s.Faction, s.Index);
        }

        state.Trail.Clear();
        state.Trail.AddRange(snapshot.Trail);
        state.TrailLeader = snapshot.TrailLeader is { } leader ? Known(state)(leader) : null;
    }

    private static Func<string, UnitId> Known(BattleState state) => id =>
        state.FindUnit(new UnitId(id))?.Id ?? throw new InvalidDataException($"Saved unit '{id}' is not on this map.");

    private static ActiveCondition Condition(BattleState state, ConditionSnapshot saved)
    {
        var definition = state.Rules.Conditions.All.FirstOrDefault(c => c.Id == saved.Id)
            ?? throw new InvalidDataException($"Saved condition '{saved.Id}' is not in the rules.");
        return new ActiveCondition(definition, saved.TurnsLeft, saved.AppliedThisTurn)
        {
            Clock = new UnitId(saved.Clock),
            Stacks = saved.Stacks,
            SourceMight = saved.SourceMight,
            DiceSteps = saved.DiceSteps,
        };
    }
}
