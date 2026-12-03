using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Creates the object of a <see cref="WallEffect"/> and makes objects warm and melt (Rulebook §12.4).
/// </summary>
internal static class WallRaiser
{
    /// <summary>
    /// Raises <paramref name="wall"/> on the free cells of the side <paramref name="clicked"/> faces
    /// (<see cref="WallShape.FreeCells"/>; the validator guarantees at least one) and records <see cref="ObjectCreated"/>.
    /// </summary>
    internal static void Raise(
        BattleState state, Unit caster, GridPos clicked, WallEffect wall, List<IBattleEvent> events)
    {
        var cells = WallShape.FreeCells(state, caster.Position, clicked, wall.OneCell);
        if (cells.Count == 0)
        {
            throw new InvalidOperationException($"Validated wall at {clicked} has no free cell.");
        }

        var definition = ObjectDefinition(wall.Id, wall.Name, wall.MaxHp,
            new BattleObject(wall.StartThermal, wall.MeltThermal, wall.ThermalPerRound)
            {
                Leaves = wall.Leaves,
                LastsAfterCombat = wall.LastsAfterCombat,
            });
        var id = state.NextObjectId(wall.Id);
        var unit = new Unit(id, definition, Faction.Neutral, cells[0], state.Rules, cells);
        state.AddObject(unit);
        events.Add(new ObjectCreated(id, wall.Name, cells, unit.Hp, unit.Thermal.Value));
        TerrainEffects.Place(state, cells, events); // the object replaces the ground of its cells (Rulebook §4.8)
    }

    /// <summary>
    /// The definition of a raised wall object (also rebuilt from a saved game, PROJECT_SPEC §4.11): no attributes, no
    /// Defense, no items.
    /// </summary>
    internal static UnitDefinition ObjectDefinition(string id, string name, int maxHp, BattleObject battleObject) =>
        new(id, name, maxHp, Defense: 0, Stride: 0, default, [], []) { BattleObject = battleObject };

    /// <summary>
    /// End of a round (Rulebook §5.3, §12.4): every living object changes by its
    /// <c>ThermalPerRound</c> (cause <c>Ambient</c>) and passes that change, reversed, to every living unit touching it
    /// (8 neighbours of any of its cells, each unit once): a Cryo Barrier warming +1 chills its neighbours by 1, through the
    /// normal thermal rules (they may overload; nobody's Intellect applies). Then it melts if warm enough, and defeats
    /// are resolved (which may end the battle).
    /// </summary>
    internal static void EndOfRound(BattleState state, IDiceRoller dice, List<IBattleEvent> events)
    {
        var objects = state.Units.Where(u => u.IsObject && u.IsAlive).ToList();
        var touched = new List<Unit>();
        foreach (var wall in objects)
        {
            if (state.Phase == BattlePhase.Ended)
            {
                break;
            }

            var before = wall.Thermal.Value;
            StateOps.ChangePool(
                wall, PoolKind.Thermal, wall.Definition.BattleObject!.ThermalPerRound, ResourceChangeCause.Ambient, events);
            var change = wall.Thermal.Value - before;
            if (change != 0)
            {
                foreach (var unit in Neighbours(state, wall))
                {
                    ThermalShock.Shift(state, unit, -change, ResourceChangeCause.Ambient, dice, events);
                    touched.Add(unit);
                }
            }

            MeltIfWarm(state, wall, events);
            StateOps.ResolveDefeats(state, [wall, .. touched], events);
        }
    }

    /// <summary>Living creatures (not objects) on any of the 8 cells around <paramref name="wall"/>'s cells, each once.</summary>
    internal static IReadOnlyList<Unit> Neighbours(BattleState state, Unit wall) =>
        state.Units
            .Where(u => u.IsAlive && !u.IsObject
                && wall.Cells.Any(c => Math.Max(Math.Abs(c.X - u.Position.X), Math.Abs(c.Y - u.Position.Y)) == 1))
            .ToList();

    /// <summary>
    /// An object at or above its melt thermal melts: <see cref="ObjectMelted"/>, HP to 0 (the caller resolves the
    /// defeat, which frees its cells and leaves its terrain: water, Rulebook §12.4).
    /// </summary>
    internal static void MeltIfWarm(BattleState state, Unit unit, List<IBattleEvent> events)
    {
        if (unit.Definition.BattleObject is { MeltThermal: { } melt } && unit.IsAlive && unit.Thermal.Value >= melt)
        {
            unit.Hp = 0;
            events.Add(new ObjectMelted(unit.Id));
        }
    }
}
