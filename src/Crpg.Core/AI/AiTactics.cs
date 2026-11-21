using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>Building blocks shared by the brains (spec §3.11).</summary>
internal static class AiTactics
{
    /// <summary>Living units hostile to <paramref name="self"/>.</summary>
    internal static IEnumerable<Unit> Enemies(AiContext context, Unit self) =>
        context.State.Units.Where(u => u.IsAlive && u.Faction != self.Faction);

    /// <summary>
    /// A valid attack now: target with the lowest HP, then the nearest, then by id; the first of the unit's abilities
    /// (in order) that is valid against it. Null when nothing can be attacked.
    /// </summary>
    internal static ICommand? BestAttack(AiContext context, Unit self) =>
        Enemies(context, self)
            .OrderBy(e => e.Hp)
            .ThenBy(e => Octagonal.Distance(self.Position, e.Position))
            .ThenBy(e => e.Id.Value, StringComparer.Ordinal)
            .SelectMany(target => self.Abilities.Select(a => new UseAbilityCommand(self.Id, a.Id, target.Position)))
            .FirstOrDefault(command => context.Validate(command).IsValid);

    /// <summary>True when some ability of <paramref name="self"/> could hit some enemy standing still, from <paramref name="cell"/> (range + LOS).</summary>
    internal static bool CanAttackFrom(AiContext context, Unit self, GridPos cell) =>
        Enemies(context, self).Any(enemy => self.Abilities.Any(ability =>
            ability.TargetRule == TargetRule.Enemy
            && AbilityTargeting.IsInRange(ability, cell, enemy.Position)
            && (!ability.RequiresLineOfSight || LineOfSight.HasLineOfSight(context.State.Map, cell, enemy.Position))));

    /// <summary>Distance from <paramref name="cell"/> to the closest enemy (octagonal).</summary>
    internal static int DistanceToNearestEnemy(AiContext context, Unit self, GridPos cell) =>
        Enemies(context, self).Select(e => Octagonal.Distance(cell, e.Position)).DefaultIfEmpty(int.MaxValue).Min();

    /// <summary>
    /// Walks as far along <paramref name="path"/> as this turn's movement allows. Null when not even one step is
    /// affordable, so the caller can end the turn instead of issuing an empty move.
    /// </summary>
    internal static MoveCommand? MoveAlong(Unit self, GridPath path)
    {
        var budget = self.Resources.MovePoints;
        var parity = self.Resources.DiagonalParity;
        var spent = 0;
        GridPos? furthest = null;
        for (var i = 1; i < path.Cells.Count; i++)
        {
            var diagonal = Octagonal.IsDiagonal(path.Cells[i - 1], path.Cells[i]);
            spent += diagonal ? Octagonal.DiagonalStepCost(parity) : Octagonal.OrthogonalStepCost;
            parity = diagonal ? 1 - parity : parity;
            if (spent > budget)
            {
                break;
            }

            furthest = path.Cells[i];
        }

        return furthest is { } cell ? new MoveCommand(self.Id, cell) : null;
    }

    /// <summary>Deterministic final tie-break for cells: row, then column.</summary>
    internal static IOrderedEnumerable<T> ThenByCell<T>(this IOrderedEnumerable<T> source, Func<T, GridPos> cell) =>
        source.ThenBy(x => cell(x).Y).ThenBy(x => cell(x).X);
}
