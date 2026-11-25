using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>Building blocks shared by the brains (spec §3.11, §3.12).</summary>
internal static class AiTactics
{
    /// <summary>Movement points a provoked opportunity attack counts as when the AI compares destinations (spec §3.9).</summary>
    internal const int ProvocationPenalty = 6;

    /// <summary>Path cost to <paramref name="cell"/> plus <see cref="ProvocationPenalty"/> per opportunity attack on the way.</summary>
    internal static int PenalizedCost(AiContext context, ReachableArea area, GridPos cell) =>
        area.CostTo(cell) + (ProvocationPenalty * context.Provocations(area.PathTo(cell).Cells));

    /// <summary>Living units hostile to <paramref name="self"/> in the combat (enemies outside it are left alone).</summary>
    internal static IEnumerable<Unit> Enemies(AiContext context, Unit self) =>
        context.State.Units.Where(u =>
            u.IsAlive && !u.IsObject && u.Faction != self.Faction && context.State.IsCombatant(u.Id));

    /// <summary>
    /// A valid attack now with a usable ability matching <paramref name="filter"/>: target with the lowest HP, then the
    /// nearest, then by id; the first matching ability (in order) valid against it. Null when nothing qualifies.
    /// </summary>
    internal static ICommand? BestAttack(AiContext context, Unit self, Func<AbilityDefinition, bool> filter) =>
        Enemies(context, self)
            .OrderBy(e => e.Hp)
            .ThenBy(e => Octagonal.Distance(self.Position, e.Position))
            .ThenBy(e => e.Id.Value, StringComparer.Ordinal)
            .SelectMany(target => self.Abilities.Where(filter)
                .Select(a => new UseAbilityCommand(self.Id, a.Id, target.Position)))
            .FirstOrDefault(command => context.Validate(command).IsValid);

    /// <summary>True when <paramref name="ability"/> could hit some enemy (range + LOS) if used from <paramref name="cell"/>.</summary>
    internal static bool CanHitFrom(AiContext context, Unit self, AbilityDefinition ability, GridPos cell) =>
        ability.TargetRule == TargetRule.Enemy
        && (ability.Delivery != Delivery.Ranged || !context.State.Steam.Contains(cell)) // Blind in steam (MAGIC_SPEC §7.29)
        && Enemies(context, self).Any(enemy =>
            AbilityTargeting.IsInRange(ability, cell, enemy.Position)
            && (!ability.RequiresLineOfSight || LineOfSight.HasLineOfSight(context.State.MapFor(ability.Delivery), cell, enemy.Position)));

    /// <summary>True when any of <paramref name="abilities"/> could hit some enemy from <paramref name="cell"/>.</summary>
    internal static bool CanAttackFrom(AiContext context, Unit self, IEnumerable<AbilityDefinition> abilities, GridPos cell) =>
        abilities.Any(a => CanHitFrom(context, self, a, cell));

    /// <summary>Distance from <paramref name="cell"/> to the closest enemy (octagonal).</summary>
    internal static int DistanceToNearestEnemy(AiContext context, Unit self, GridPos cell) =>
        Enemies(context, self).Select(e => Octagonal.Distance(cell, e.Position)).DefaultIfEmpty(int.MaxValue).Min();

    /// <summary>
    /// True when <paramref name="ability"/> is a weapon or innate attack of <paramref name="delivery"/> that the unit could
    /// use with its current ammunition (a bow with no arrows is not a ranged option, spec §3.12).
    /// </summary>
    internal static bool IsUsableAttack(Unit self, AbilityDefinition ability, Delivery delivery) =>
        ability.IsAttack && ability.Delivery == delivery
        && (ability.Ammunition is not { } ammo || self.Inventory.HasAmmunition(ammo));

    /// <summary>Mean damage of one non-critical hit.</summary>
    internal static double AverageDamage(AbilityDefinition ability) => (ability.Damage.Min + ability.Damage.Max) / 2.0;

    /// <summary>
    /// The weapon to fight with for abilities of <paramref name="delivery"/>: the equipped weapon if it has one (keep what
    /// is in hand), else the carried weapon with the best average damage — reusable ones before ones that are consumed.
    /// </summary>
    internal static WeaponDefinition? PreferredWeapon(Unit self, Delivery delivery)
    {
        bool Usable(AbilityDefinition a) => IsUsableAttack(self, a, delivery);
        if (self.EquippedWeapon is { } held && held.Abilities.Any(a => Usable(a) && !a.ConsumesWeapon))
        {
            return held;
        }

        return self.Inventory.Weapons
            .Where(w => w.Abilities.Any(Usable))
            .OrderBy(w => w.Abilities.Where(Usable).All(a => a.ConsumesWeapon))
            .ThenByDescending(w => w.Abilities.Where(Usable).Max(AverageDamage))
            .FirstOrDefault();
    }

    /// <summary>Abilities of <paramref name="delivery"/> the unit can use with <paramref name="weapon"/> in hand (plus innate).</summary>
    internal static IEnumerable<AbilityDefinition> AbilitiesWith(Unit self, WeaponDefinition? weapon, Delivery delivery) =>
        (weapon?.Abilities ?? []).Concat(self.Definition.InnateAbilities).Where(a => IsUsableAttack(self, a, delivery));

    /// <summary>An equip command for <paramref name="weapon"/> when it is not in hand and equipping is allowed now; else null.</summary>
    internal static ICommand? EquipIfNeeded(AiContext context, Unit self, WeaponDefinition? weapon)
    {
        if (weapon is null || self.EquippedWeapon?.Id == weapon.Id)
        {
            return null;
        }

        var command = new EquipItemCommand(self.Id, weapon.Id, EquipmentSlot.RightHand);
        return context.Validate(command).IsValid ? command : null;
    }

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

    /// <summary>
    /// A move toward a cell from which one of <paramref name="abilities"/> could hit an enemy: the reachable firing cell
    /// (least movement, then farthest from enemies) if there is one this turn, else as far as possible toward the
    /// cheapest firing cell overall. Null when there is none.
    /// </summary>
    internal static ICommand? MoveToFire(AiContext context, Unit self, IReadOnlyList<AbilityDefinition> abilities)
    {
        var area = context.Reachable();
        if (FiringCells(context, self, area, abilities).FirstOrDefault() is { } here)
        {
            return new MoveCommand(self.Id, here);
        }

        var far = context.ReachableIgnoringBudget();
        return FiringCells(context, self, far, abilities).FirstOrDefault() is { } cell
            ? MoveAlong(self, far.PathTo(cell))
            : null;
    }

    /// <summary>
    /// Cells of <paramref name="area"/> to fire from, best first: cheapest (opportunity attacks on the way count as
    /// <see cref="ProvocationPenalty"/> each), then farthest from enemies, then by cell.
    /// </summary>
    private static IEnumerable<GridPos?> FiringCells(
        AiContext context, Unit self, ReachableArea area, IReadOnlyList<AbilityDefinition> abilities) =>
        area.Cells
            .Where(cell => CanAttackFrom(context, self, abilities, cell))
            .OrderBy(cell => PenalizedCost(context, area, cell))
            .ThenByDescending(cell => DistanceToNearestEnemy(context, self, cell))
            .ThenByCell(cell => cell)
            .Select(cell => (GridPos?)cell);

    /// <summary>Deterministic final tie-break for cells: row, then column.</summary>
    internal static IOrderedEnumerable<T> ThenByCell<T>(this IOrderedEnumerable<T> source, Func<T, GridPos> cell) =>
        source.ThenBy(x => cell(x).Y).ThenBy(x => cell(x).X);
}
