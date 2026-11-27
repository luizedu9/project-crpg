using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// How AI casters use the Flow school (PROJECT_SPEC §4.8, Rulebook §4.9): walking to water when a water spell lacks it,
/// hauling water under an enemy with Draw Water, and the slide path its scoring shares (<see cref="AiScoring"/>).
/// </summary>
internal static class FlowTactics
{
    /// <summary>
    /// A move toward water (Rulebook §4.9) when the unit knows a water spell it can't cast only for lack of water:
    /// to the reachable cell with a wet cell within reach — cheapest, then nearest to an enemy, then by cell — else as
    /// far as it can toward the cheapest such cell. Null when there's no such spell, no water or no step to take.
    /// </summary>
    internal static ICommand? MoveToWater(AiContext context, Unit self)
    {
        var state = context.State;
        var thirsty = self.Abilities.Any(a => a.Spell?.Cost is WaterAndManaCost
            && a.Spell.Cost.Plan(self, state).Reason == ValidationReason.NotEnoughWater
            && a.Spell.Cost.Plan(self) is { IsAffordable: true, CastsWithHp: false });
        if (!thirsty || state.Water.Count == 0)
        {
            return null;
        }

        bool NearWater(GridPos c) => state.Water.Any(w => Octagonal.Distance(c, w) <= state.Rules.Magic.WaterReach);
        var area = context.Reachable();
        var here = Best(context, self, area, NearWater);
        if (here is { } cell && cell != self.Position)
        {
            return AiTactics.MoveTo(context, self, cell);
        }

        var far = context.ReachableIgnoringBudget();
        return Best(context, self, far, NearWater) is { } goal && goal != self.Position
            ? AiTactics.MoveAlong(context, self, far.PathTo(goal))
            : null;
    }

    /// <summary>
    /// Draw Water under an enemy (bonus action, Rulebook §13): the nearest enemy in its range on a dry cell and not
    /// already Wet, so it starts its turn soaked. Null when no such cast is valid.
    /// </summary>
    internal static ICommand? DrawWaterUnderEnemy(AiContext context, Unit self)
    {
        if (self.Resources.Tokens < 1)
        {
            return null;
        }

        var wet = context.State.Rules.Conditions.Wet.Id;
        return self.Abilities
            .Where(a => a.Spell is { } s && s.Effects.Any(e => e is DrawWaterEffect))
            .SelectMany(spell => AiTactics.Enemies(context, self)
                .Where(e => !e.HasCondition(wet))
                .OrderBy(e => Octagonal.Distance(self.Position, e.Position))
                .ThenBy(e => e.Id.Value, StringComparer.Ordinal)
                .Select(e => (ICommand)new UseAbilityCommand(self.Id, spell.Id, e.Position)))
            .FirstOrDefault(c => context.Validate(c).IsValid);
    }

    private static GridPos? Best(AiContext context, Unit self, ReachableArea area, Func<GridPos, bool> wanted) =>
        area.Cells
            .Where(wanted)
            .OrderBy(c => area.CostTo(c))
            .ThenBy(c => AiTactics.Enemies(context, self).Select(e => Octagonal.Distance(c, e.Position)).DefaultIfEmpty(0).Min())
            .ThenBy(c => c.Y)
            .ThenBy(c => c.X)
            .Select(c => (GridPos?)c)
            .FirstOrDefault();

    /// <summary>The cells <paramref name="unit"/> would slide onto (start excluded) and whether it would stop early.</summary>
    internal static (List<GridPos> Path, bool Stopped) SlidePath(AiContext context, Unit unit, (int Dx, int Dy) d, int cells)
    {
        var path = new List<GridPos>();
        var current = unit.Position;
        while (path.Count < cells)
        {
            var next = current.Offset(d.Dx, d.Dy);
            if (!GridDirection.CanStep(context.State.Map, current, d.Dx, d.Dy)
                || context.State.UnitAt(next) is { } other && other.Id != unit.Id)
            {
                return (path, true);
            }

            current = next;
            path.Add(current);
        }

        return (path, false);
    }
}
