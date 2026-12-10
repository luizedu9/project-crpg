using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>Building blocks shared by the brains (PROJECT_SPEC §4.8, Rulebook §8).</summary>
internal static class AiTactics
{
    /// <summary>Movement points a provoked opportunity attack counts as when the AI compares destinations (Rulebook §6.2).</summary>
    internal const int ProvocationPenalty = 6;

    /// <summary>Movement points each burning cell entered on the way counts as (`1d4` Fire and +2 heat, Rulebook §4.9).</summary>
    internal const int BurningPenalty = 4;

    /// <summary>
    /// The planned cost to <paramref name="cell"/> (a cell of <paramref name="area"/>): the hazard-steered path cost
    /// (<see cref="AiContext.ReachableIgnoringBudget"/>: <see cref="BurningPenalty"/> per burning cell entered) plus
    /// <see cref="ProvocationPenalty"/> per opportunity attack on that path.
    /// </summary>
    internal static int PenalizedCost(AiContext context, ReachableArea area, GridPos cell)
    {
        var planned = context.ReachableIgnoringBudget();
        var path = planned.TryGetPath(cell) ?? area.PathTo(cell);
        var cost = planned.CanReach(cell) ? planned.CostTo(cell) : area.CostTo(cell);
        return cost + (ProvocationPenalty * context.Provocations(path.Cells));
    }

    /// <summary>
    /// A move to <paramref name="destination"/> (reachable this turn) along the hazard-steered path when it fits as well
    /// as the plain one (same tokens left), in legs (<see cref="Leg"/>); otherwise the plain move.
    /// </summary>
    internal static MoveCommand MoveTo(AiContext context, Unit self, GridPos destination)
    {
        var planned = context.ReachableIgnoringBudget().TryGetPath(destination);
        var plain = context.WalkPath(destination);
        if (planned is not null && plain is not null)
        {
            var walk = Walk(context.State, self, planned.Cells);
            if (walk.Reached == planned.Cells.Count - 1
                && walk.After.Tokens >= Walk(context.State, self, plain.Cells).After.Tokens)
            {
                return Leg(context, self, planned.Cells, walk.Reached);
            }
        }

        return new MoveCommand(self.Id, destination);
    }

    /// <summary>
    /// The first leg of walking <paramref name="cells"/> up to index <paramref name="last"/>: a move command walks the
    /// cheapest path, which may cross fire or provoke where the planned path doesn't, so the leg ends at the farthest
    /// planned cell whose own walk has no more burning cells or opportunity attacks than the planned path to it.
    /// </summary>
    private static MoveCommand Leg(AiContext context, Unit self, IReadOnlyList<GridPos> cells, int last)
    {
        for (var end = last; end > 1; end--)
        {
            var prefix = cells.Take(end + 1).ToList();
            if (context.WalkPath(cells[end]) is { } walk
                && Hazards(context, self, walk.Cells) <= Hazards(context, self, prefix)
                && context.Provocations(walk.Cells) <= context.Provocations(prefix))
            {
                return new MoveCommand(self.Id, cells[end]);
            }
        }

        return new MoveCommand(self.Id, cells[1]);
    }

    private static int Hazards(AiContext context, Unit self, IReadOnlyList<GridPos> cells) =>
        self.IgnoresGroundStates ? 0 : cells.Skip(1).Count(c => context.State.Ground.Has(c, Terrain.GroundState.Burning));

    /// <summary>Living units hostile to <paramref name="self"/> in the combat (enemies outside it are left alone).</summary>
    internal static IEnumerable<Unit> Enemies(AiContext context, Unit self) =>
        context.State.Units.Where(u =>
            u.IsAlive && !u.IsObject && u.Faction != self.Faction && context.State.IsCombatant(u.Id));

    /// <summary>Downed heroes hostile to <paramref name="self"/> in the combat (Rulebook §3.3): attacked only as a last resort.</summary>
    internal static IEnumerable<Unit> DownedEnemies(AiContext context, Unit self) =>
        context.State.Units.Where(u => u.IsDowned && u.Faction != self.Faction && context.State.IsCombatant(u.Id));

    /// <summary>
    /// The best valid attack now with an ability matching <paramref name="filter"/> (<see cref="AiScoring.BestAttack"/>:
    /// expected value per token; ties → lowest HP, nearest, id). Null when nothing qualifies.
    /// </summary>
    internal static ICommand? BestAttack(AiContext context, Unit self, Func<AbilityDefinition, bool> filter) =>
        AiScoring.BestAttack(context, self, filter)?.Command;

    /// <summary>True when <paramref name="ability"/> could hit some enemy (range + LOS) if used from <paramref name="cell"/>.</summary>
    internal static bool CanHitFrom(AiContext context, Unit self, AbilityDefinition ability, GridPos cell) =>
        ability.TargetRule == TargetRule.Enemy
        && (ability.Delivery != Delivery.Ranged || !context.State.Steam.Contains(cell)) // Blind in steam (Rulebook §4.9)
        && Enemies(context, self).Any(enemy =>
            AbilityTargeting.IsInRange(ability, cell, enemy.Position)
            && (!ability.RequiresLineOfSight || Magic.Warp.CurvesFrom(context.State, self, cell, ability)
                || LineOfSight.HasLineOfSight(context.State.MapFor(ability.Delivery), cell, enemy.Position)));

    /// <summary>True when any of <paramref name="abilities"/> could hit some enemy from <paramref name="cell"/>.</summary>
    internal static bool CanAttackFrom(AiContext context, Unit self, IEnumerable<AbilityDefinition> abilities, GridPos cell) =>
        abilities.Any(a => CanHitFrom(context, self, a, cell));

    /// <summary>Distance from <paramref name="cell"/> to the closest enemy (octagonal).</summary>
    internal static int DistanceToNearestEnemy(AiContext context, Unit self, GridPos cell) =>
        Enemies(context, self).Select(e => Octagonal.Distance(cell, e.Position)).DefaultIfEmpty(int.MaxValue).Min();

    /// <summary>
    /// True when <paramref name="ability"/> is a weapon or innate attack of <paramref name="delivery"/> that the unit could
    /// use with its current ammunition (a bow with no arrows is not a ranged option, Rulebook §8).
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

    /// <summary>The walk of <paramref name="cells"/> for <paramref name="self"/> now, ground states included (Rulebook §4.3, §4.9).</summary>
    internal static StrideWalk Walk(Battle.IReadOnlyBattleState state, Unit self, IReadOnlyList<GridPos> cells) =>
        StrideSteps.For(
            self, state.Map, cells, state.Rules.Terrain.HeavyGroundCostMultiplier,
            stride: Magic.Tailwind.StrideOf(state, self));

    /// <summary>
    /// Walks as far along <paramref name="path"/> as this turn's movement allows, in legs that keep to it
    /// (<see cref="Leg"/>). Null when not even one step is affordable, so the caller can end the turn instead of issuing
    /// an empty move.
    /// </summary>
    internal static MoveCommand? MoveAlong(AiContext context, Unit self, GridPath path)
    {
        var walk = Walk(context.State, self, path.Cells);
        return walk.Reached > 0 ? Leg(context, self, path.Cells, walk.Reached) : null;
    }

    /// <summary>Whether walking all of <paramref name="path"/> now leaves a token to act on arrival (Rulebook §5.2).</summary>
    internal static bool ArrivesWithTokens(Battle.IReadOnlyBattleState state, Unit self, GridPath path)
    {
        var walk = Walk(state, self, path.Cells);
        return walk.Reached == path.Cells.Count - 1 && walk.After.Tokens >= 1;
    }

    /// <summary>
    /// A move toward a cell from which one of <paramref name="abilities"/> could hit an enemy: the reachable firing cell
    /// (least movement, then farthest from enemies) if there is one this turn, else as far as possible toward the
    /// cheapest firing cell overall. Null when there is none.
    /// </summary>
    internal static ICommand? MoveToFire(AiContext context, Unit self, IReadOnlyList<AbilityDefinition> abilities)
    {
        if (abilities.Count == 0 || CanAttackFrom(context, self, abilities, self.Position))
        {
            return null; // already where it can fire: only tokens are short, walking away won't help
        }

        var area = context.Reachable(abilities.Min(self.TokenCost));
        if (FiringCells(context, self, area, abilities).FirstOrDefault() is { } here)
        {
            return MoveTo(context, self, here);
        }

        var far = context.ReachableIgnoringBudget();
        return FiringCells(context, self, far, abilities).FirstOrDefault() is { } cell
            ? MoveAlong(context, self, far.PathTo(cell))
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
