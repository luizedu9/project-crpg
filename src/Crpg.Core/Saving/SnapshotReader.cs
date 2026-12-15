using Crpg.Core.Battle;
using Crpg.Core.Conditions;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Saving;

/// <summary>
/// Applies a <see cref="BattleSnapshot"/> over a fresh <see cref="BattleState"/> of the same setup (PROJECT_SPEC §4.11).
/// Content the game no longer has is left out with a warning (<see cref="RestoreLookup"/>); the map's content edits are
/// settled afterwards (<see cref="SnapshotRepair"/>).
/// </summary>
internal static class SnapshotReader
{
    /// <summary>
    /// Puts the snapshot's state in <paramref name="state"/>: raised objects are built again and every saved unit takes
    /// its saved values. Ids pass through <paramref name="aliases"/>; what the content lacks is left out and told in
    /// <paramref name="warnings"/>. Throws <see cref="InvalidDataException"/> only when the acting unit is gone.
    /// </summary>
    internal static void Apply(
        BattleState state,
        BattleSnapshot snapshot,
        Func<string, ItemDefinition?> items,
        SaveAliases aliases,
        ICollection<string> warnings)
    {
        var find = new RestoreLookup(state, items, aliases, warnings);
        var saved = new HashSet<UnitId>();
        foreach (var unit in snapshot.Units)
        {
            if (RestoreUnit(find, unit) is { } id)
            {
                saved.Add(id);
            }
        }

        SnapshotRepair.BenchUnsaved(find, saved);
        RestoreTerrain(state, snapshot);
        state.RestoreDrops(
            snapshot.Drops.Select(d => find.Stack(d.Stack.Item, d.Stack.Quantity) is { } stack
                    ? new Drop(d.Id, d.Cell, find.Id(d.From), stack)
                    : null)
                .OfType<Drop>(),
            snapshot.NextDropId);
        RestoreTurnOrder(find, snapshot);
        SnapshotFields.Restore(find, snapshot);
        SnapshotRepair.MoveStranded(find);
    }

    private static UnitId? RestoreUnit(RestoreLookup find, UnitSnapshot saved)
    {
        var state = find.State;
        var id = find.Id(saved.Id);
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
            find.Warn($"'{saved.Id}' is no longer on this map; left out.");
            return null;
        }

        unit.Position = saved.Position;
        unit.Facing = saved.Facing;
        unit.Resources = saved.Resources;
        unit.HasReaction = saved.HasReaction;
        unit.SetPool(PoolKind.Kinetic, unit.Kinetic.WithValue(saved.Kinetic.Value)); // the maximum is today's rules'
        if (saved.Heat.Max > 0)
        {
            unit.SetPool(PoolKind.Heat, saved.Heat); // a save from before Heat (Rulebook §9.5) keeps the fresh pool
        }

        unit.Restore(
            saved.Conditions.Select(c => find.Condition(c, unit)).OfType<ActiveCondition>(),
            saved.Stock
                .Select(s => (Item: find.ItemId(s.Key), Left: s.Value))
                .Where(s => s.Item is not null)
                .ToDictionary(s => s.Item!, s => s.Left));
        unit.BoostedComponent = saved.BoostedComponent;
        RestoreInventory(find, unit, saved);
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
        unit.Hp = Math.Min(saved.Hp, unit.MaxHp); // after level and gear: a lowered maximum caps it
        return unit.Id;
    }

    private static void RestoreInventory(RestoreLookup find, Unit unit, UnitSnapshot saved)
    {
        var equipped = new List<KeyValuePair<EquipmentSlot, ItemStack>>();
        foreach (var e in saved.Equipment)
        {
            if (find.Stack(e.Item, e.Quantity) is { } stack)
            {
                equipped.Add(KeyValuePair.Create(e.Slot, stack));
            }
        }

        unit.Inventory.Restore(
            saved.Bag.Select(s => find.Stack(s.Item, s.Quantity)).OfType<ItemStack>(), equipped, saved.Gold);
        unit.RefreshGear();
        if (saved.Components is { Count: 3 } components) // a save from before components (Rulebook §9.8) keeps them full
        {
            for (var i = 0; i < 3; i++)
            {
                unit.SetPool(Unit.Components[i], unit.Pool(Unit.Components[i]).WithValue(components[i].Value));
            }
        }
    }

    private static void RestoreTerrain(BattleState state, BattleSnapshot snapshot)
    {
        state.Ground.Reset();
        foreach (var entry in snapshot.Ground.Where(e => state.Map.Contains(e.Cell)))
        {
            state.Ground.Add(entry.Cell, entry.Kind, entry.Rounds);
            state.Ground.RestoreDiceSteps(entry.Cell, entry.Kind, entry.DiceSteps);
        }

        state.AreaEffects.Reset();
        foreach (var entry in snapshot.AreaEffects.Where(e => state.Map.Contains(e.Cell)))
        {
            state.AreaEffects.Add(entry.Cell, entry.Kind, entry.Rounds);
            state.AreaEffects.RestoreDiceSteps(entry.Cell, entry.Kind, entry.DiceSteps);
        }
    }

    /// <summary>
    /// The initiative, acting unit, phase and combat: units no longer on the map leave the order (the acting index
    /// follows); the acting unit itself gone is a damaged save.
    /// </summary>
    private static void RestoreTurnOrder(RestoreLookup find, BattleSnapshot snapshot)
    {
        var state = find.State;
        var order = new List<UnitId>();
        var active = snapshot.ActiveIndex;
        for (var i = 0; i < snapshot.Initiative.Count; i++)
        {
            if (find.Known(snapshot.Initiative[i]) is { } id)
            {
                order.Add(id);
            }
            else if (i < snapshot.ActiveIndex)
            {
                active--;
            }
            else if (i == snapshot.ActiveIndex && snapshot.Phase == BattlePhase.InProgress)
            {
                throw new InvalidDataException($"The acting unit '{snapshot.Initiative[i]}' is no longer on this map.");
            }
        }

        state.SetInitiative(order);
        state.ActiveIndex = Math.Max(0, active);
        state.Round = snapshot.Round;
        state.Phase = snapshot.Phase;
        state.Winner = snapshot.Winner;
        state.SetCombatants(snapshot.Combatants.Select(find.Known).OfType<UnitId>());
        state.Scores.Clear();
        foreach (var s in snapshot.Scores)
        {
            if (find.Known(s.Unit) is { } unit)
            {
                state.Scores[unit] = new InitiativeScore(unit, s.Total, s.Finesse, s.Faction, s.Index);
            }
        }

        state.Trail.Clear();
        state.Trail.AddRange(snapshot.Trail);
        state.TrailLeader = snapshot.TrailLeader is { } leader ? find.Known(leader) : null;
    }
}
