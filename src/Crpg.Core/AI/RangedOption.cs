using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// "Can I hit someone at range this turn with anything I carry?" — used by the melee brain when it cannot reach melee
/// this turn (e.g. throw the javelin). Picks the cheapest firing position (no move first), preferring reusable abilities.
/// </summary>
internal static class RangedOption
{
    /// <summary>The next step of the best ranged option: equip, move to the firing cell, or attack; null if none exists.</summary>
    internal static ICommand? Choose(AiContext context, Unit self)
    {
        var area = context.Reachable();
        var best = Candidates(self)
            .SelectMany(c => FiringCells(context, self, area, c.Ability).Select(cell => (c.Weapon, c.Ability, Cell: cell)))
            .OrderBy(o => o.Cell == self.Position ? 0 : AiTactics.PenalizedCost(context, area, o.Cell))
            .ThenBy(o => o.Ability.ConsumesWeapon)
            .ThenByDescending(o => AiTactics.AverageDamage(o.Ability))
            .ThenByCell(o => o.Cell)
            .Select(o => (o.Weapon, o.Ability, o.Cell, Found: true))
            .FirstOrDefault();
        if (!best.Found)
        {
            return null;
        }

        var equip = AiTactics.EquipIfNeeded(context, self, best.Weapon);
        if (equip is not null || (best.Weapon is not null && self.EquippedWeapon?.Id != best.Weapon.Id))
        {
            return equip;
        }

        return best.Cell == self.Position
            ? AiTactics.BestAttack(context, self, a => a.Id == best.Ability.Id)
            : AiTactics.MoveTo(context, self, best.Cell);
    }

    private static IEnumerable<(WeaponDefinition? Weapon, AbilityDefinition Ability)> Candidates(Unit self) =>
        self.Inventory.Weapons
            .SelectMany(w => w.Abilities.Select(a => ((WeaponDefinition?)w, a)))
            .Concat(self.Definition.InnateAbilities.Select(a => ((WeaponDefinition?)null, a)))
            .Where(c => AiTactics.IsUsableAttack(self, c.Item2, Delivery.Ranged));

    private static IEnumerable<GridPos> FiringCells(AiContext context, Unit self, ReachableArea area, AbilityDefinition ability) =>
        area.Cells.Prepend(self.Position).Where(cell => AiTactics.CanHitFrom(context, self, ability, cell));
}
