using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// How AI casters use the Flow school (PROJECT_SPEC §4.8, Rulebook §4.9): scoring what a slide or a soak does to the enemies in an
/// area (Gust, Tidal Wave), walking to water when a water spell lacks it, and hauling water under an enemy with Draw Water.
/// </summary>
internal static class FlowTactics
{
    private const double SoakBonus = 2;
    private const double DamageWeight = 0.5;

    /// <summary>
    /// The Flow part of an area cast on <paramref name="units"/> toward <paramref name="cell"/>: per enemy, +2 for each
    /// condition it gives that the enemy lacks (Tidal Wave's Wet), and for a slide +2 when the enemy would slide into water
    /// (not yet Wet) and +0.5 per point of the average collision when it would stop early (a wall, an edge, a unit).
    /// </summary>
    internal static double AreaScore(AiContext context, Unit self, GridPos cell, IReadOnlyList<Unit> units, SpellDefinition spell)
    {
        var state = context.State;
        var conditions = spell.Effects.OfType<ApplyConditionEffect>().ToList();
        var slide = spell.Effects.OfType<SlideEffect>().FirstOrDefault();
        var direction = cell == self.Position ? (0, 0) : GridDirection.Snap(self.Position, cell);
        var score = 0.0;
        foreach (var enemy in units.Where(u => u.Faction != self.Faction && !u.IsObject))
        {
            var soaked = false;
            foreach (var condition in conditions.Where(c => !enemy.HasCondition(c.ConditionId)))
            {
                score += SoakBonus;
                soaked |= condition.ConditionId == state.Rules.Conditions.Wet.Id;
            }

            if (slide is null || direction == (0, 0))
            {
                continue;
            }

            var (path, stopped) = SlidePath(context, enemy, direction, slide.Cells);
            if (!soaked && !enemy.HasCondition(state.Rules.Conditions.Wet.Id) && path.Any(state.IsWet))
            {
                score += SoakBonus;
            }

            if (stopped)
            {
                var might = slide.AddsMight ? self.DamageBonus : 0;
                score += (((slide.CollisionDamage.Min + slide.CollisionDamage.Max) / 2.0) + might) * DamageWeight;
            }
        }

        return score;
    }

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
            return new MoveCommand(self.Id, cell);
        }

        var far = context.ReachableIgnoringBudget();
        return Best(context, self, far, NearWater) is { } goal && goal != self.Position
            ? AiTactics.MoveAlong(context.State, self, far.PathTo(goal))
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
    private static (List<GridPos> Path, bool Stopped) SlidePath(AiContext context, Unit unit, (int Dx, int Dy) d, int cells)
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
