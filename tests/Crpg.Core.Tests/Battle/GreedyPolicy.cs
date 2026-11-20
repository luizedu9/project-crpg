using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Minimal test-only controller for headless battles (the real AI is M6): attack the weakest valid target,
/// otherwise move to the cheapest cell from which an attack is possible, otherwise close in, then end turn.
/// </summary>
public static class GreedyPolicy
{
    /// <summary>Plays the active unit's whole turn; <paramref name="afterEachCommand"/> runs after every accepted command.</summary>
    public static IReadOnlyList<IBattleEvent> PlayTurn(BattleEngine engine, Action afterEachCommand)
    {
        var events = new List<IBattleEvent>();
        var id = engine.State.ActiveUnit ?? throw new InvalidOperationException("No active unit.");
        if (!TryAttack(engine, id, events, afterEachCommand))
        {
            Approach(engine, id, events, afterEachCommand);
            TryAttack(engine, id, events, afterEachCommand);
        }

        if (engine.State.Phase == BattlePhase.InProgress)
        {
            Run(engine, new EndTurnCommand(id), events, afterEachCommand);
        }

        return events;
    }

    private static bool TryAttack(BattleEngine engine, UnitId id, List<IBattleEvent> events, Action check)
    {
        var unit = engine.State.GetUnit(id);
        foreach (var target in Enemies(engine.State, unit).OrderBy(e => e.Hp).ThenBy(e => e.Id.Value))
        {
            foreach (var ability in unit.Abilities)
            {
                var command = new UseAbilityCommand(id, ability.Id, target.Position);
                if (engine.Validate(command).IsValid)
                {
                    Run(engine, command, events, check);
                    return true;
                }
            }
        }

        return false;
    }

    private static void Approach(BattleEngine engine, UnitId id, List<IBattleEvent> events, Action check)
    {
        var state = engine.State;
        var unit = state.GetUnit(id);
        var enemies = Enemies(state, unit).Select(e => e.Position).ToList();
        var area = engine.GetReachable(id);
        if (area.Cells.Count == 0)
        {
            return;
        }

        int Nearest(GridPos cell) => enemies.Min(e => Octagonal.Distance(cell, e));
        var ordered = area.Cells.OrderBy(area.CostTo).ThenBy(c => c.Y).ThenBy(c => c.X).ToList();
        var attackCell = ordered.Where(c => CanAttackFrom(state, unit, c, enemies)).Select(c => (GridPos?)c).FirstOrDefault();
        var closer = ordered.OrderBy(Nearest).First();
        var destination = attackCell ?? (Nearest(closer) < Nearest(unit.Position) ? closer : (GridPos?)null);
        if (destination is { } cell)
        {
            Run(engine, new MoveCommand(id, cell), events, check);
        }
    }

    private static bool CanAttackFrom(IReadOnlyBattleState state, Unit unit, GridPos cell, List<GridPos> enemies) =>
        unit.Abilities.Any(a => enemies.Any(e =>
            AbilityTargeting.IsInRange(a, cell, e)
            && (!a.RequiresLineOfSight || LineOfSight.HasLineOfSight(state.Map, cell, e))));

    private static IEnumerable<Unit> Enemies(IReadOnlyBattleState state, Unit unit) =>
        state.Units.Where(u => u.IsAlive && u.Faction != unit.Faction);

    private static void Run(BattleEngine engine, ICommand command, List<IBattleEvent> events, Action check)
    {
        var result = engine.Execute(command);
        Assert.True(result.IsAccepted, $"{command} was rejected: {result.Reason}");
        events.AddRange(result.Events);
        check();
    }
}
