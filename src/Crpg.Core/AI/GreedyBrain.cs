using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// Interim brain for every unit until the M6 melee/ranged brains: attack the weakest valid target; otherwise
/// walk to the cheapest cell an attack is possible from; otherwise get strictly closer; then end the turn.
/// </summary>
public sealed class GreedyBrain : IAiBrain
{
    /// <inheritdoc />
    public ICommand ChooseNext(AiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var self = context.Self;
        if (self.Resources.Actions < 1)
        {
            return new EndTurnCommand(self.Id);
        }

        return FindAttack(context, self) ?? FindApproach(context, self) ?? new EndTurnCommand(self.Id);
    }

    private static ICommand? FindAttack(AiContext context, Unit self)
    {
        var targets = Enemies(context, self).OrderBy(e => e.Hp).ThenBy(e => Octagonal.Distance(self.Position, e.Position));
        return targets
            .SelectMany(target => self.Abilities.Select(a => new UseAbilityCommand(self.Id, a.Id, target.Position)))
            .FirstOrDefault(command => context.Validate(command).IsValid);
    }

    private static ICommand? FindApproach(AiContext context, Unit self)
    {
        var enemies = Enemies(context, self).Select(e => e.Position).ToList();
        var area = context.Reachable();
        if (enemies.Count == 0 || area.Cells.Count == 0)
        {
            return null;
        }

        int Nearest(GridPos cell) => enemies.Min(e => Octagonal.Distance(cell, e));
        var byCost = area.Cells.OrderBy(area.CostTo).ThenBy(c => c.Y).ThenBy(c => c.X).ToList();
        var attackCell = byCost.Where(c => CanAttackFrom(context.State.Map, self, c, enemies)).Cast<GridPos?>().FirstOrDefault();
        if (attackCell is { } cell)
        {
            return new MoveCommand(self.Id, cell);
        }

        var closest = byCost.OrderBy(Nearest).First();
        return Nearest(closest) < Nearest(self.Position) ? new MoveCommand(self.Id, closest) : null;
    }

    private static bool CanAttackFrom(GridMap map, Unit self, GridPos cell, List<GridPos> enemies) =>
        self.Abilities.Any(ability => enemies.Any(enemy =>
            AbilityTargeting.IsInRange(ability, cell, enemy)
            && (!ability.RequiresLineOfSight || LineOfSight.HasLineOfSight(map, cell, enemy))));

    private static IEnumerable<Unit> Enemies(AiContext context, Unit self) =>
        context.State.Units.Where(u => u.IsAlive && u.Faction != self.Faction);
}
