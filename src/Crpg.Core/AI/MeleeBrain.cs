using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// Melee brain (PROJECT_SPEC §4.8, Rulebook §8):
/// 1. melee attack the lowest-HP enemy in reach;
/// 2. if an enemy-adjacent cell (cheapest by path cost) is reachable this turn, keep/equip the melee weapon and go;
/// 3. otherwise throw/shoot with a carried ranged weapon (equipping it, moving first if needed);
/// 4. otherwise keep/equip the melee weapon and walk toward that cell as far as movement allows. Never retreats.
/// Units without a weapon in hand re-equip their best melee weapon.
/// </summary>
public sealed class MeleeBrain : IAiBrain
{
    /// <inheritdoc />
    public ICommand ChooseNext(AiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var self = context.Self;
        ICommand end = new EndTurnCommand(self.Id);
        if (self.Resources.Tokens < 1)
        {
            return end;
        }

        var strike = AiScoring.BestAttack(context, self, a => a.IsAttack && a.Delivery == Delivery.Melee);
        var meleeWeapon = AiTactics.PreferredWeapon(self, Delivery.Melee);
        var meleeAbilities = AiTactics.AbilitiesWith(self, meleeWeapon, Delivery.Melee).ToList();
        var canMelee = meleeAbilities.Count > 0;
        var goal = MeleeGoal(context, self);
        var arrives = canMelee && goal is { } path && AiTactics.ArrivesWithTokens(context.State, self, path);
        var cast = AiScoring.BestCast(context, self, AiScoring.AffordableSpells(context.State, self));
        if (cast is { } spell
            && spell.PerToken > (strike?.PerToken ?? (arrives ? ApproachValue(context, self, goal!, meleeAbilities) : 0)))
        {
            return spell.Command; // a spell beats the swing it has now, or the one it would walk to
        }

        if (strike is { } swing)
        {
            return swing.Command;
        }

        if (arrives)
        {
            var reachable = goal!;
            return AiTactics.EquipIfNeeded(context, self, meleeWeapon) ?? AiTactics.MoveAlong(context, self, reachable) ?? end;
        }

        var ranged = RangedOption.Choose(context, self);
        if (ranged is not null)
        {
            return ranged;
        }

        var equip = canMelee ? AiTactics.EquipIfNeeded(context, self, meleeWeapon) : null;
        return equip ?? (goal is { } far ? AiTactics.MoveAlong(context, self, far) : null) ?? end;
    }

    /// <summary>
    /// Cheapest path (opportunity attacks on the way count as <see cref="AiTactics.ProvocationPenalty"/> each) to a cell
    /// adjacent to an enemy that it could strike from (line of sight: not across a corner where
    /// both side cells block sight, e.g. a wall and a Cryo Barrier), ignoring the budget (ties: enemy HP, enemy distance,
    /// cell). Without the sight check it would walk to such a cell, find no attack, head elsewhere, and come back.
    /// The unit's own cell counts (cost 0): a unit already next to an enemy but unable to attack (a caster out of mana)
    /// stays put instead of stepping from one enemy-adjacent cell to the next.
    /// </summary>
    private static GridPath? MeleeGoal(AiContext context, Unit self)
    {
        var area = context.ReachableIgnoringBudget();
        var map = context.State.Map;
        var here = self.Position;
        var goal = AiTactics.Enemies(context, self)
            .SelectMany(enemy => Neighbours(map, enemy.Position)
                .Where(cell => (cell == here || area.CanReach(cell))
                    && LineOfSight.HasLineOfSight(context.State.MeleeMap, cell, enemy.Position))
                .Select(cell => (Enemy: enemy, Cell: cell, Cost: cell == here ? 0 : AiTactics.PenalizedCost(context, area, cell))))
            .OrderBy(g => g.Cost)
            .ThenBy(g => g.Enemy.Hp)
            .ThenBy(g => Octagonal.Distance(self.Position, g.Enemy.Position))
            .ThenByCell(g => g.Cell)
            .Select(g => (GridPos?)g.Cell)
            .FirstOrDefault();
        return goal switch
        {
            null => null,
            { } cell when cell == here => new GridPath([here], 0, self.Resources.DiagonalParity), // already there
            { } cell => area.PathTo(cell),
        };
    }

    /// <summary>
    /// What walking along <paramref name="goal"/> and swinging is worth per token: the best expected melee attack on an
    /// enemy beside its end (<see cref="AiScoring.AttackValue"/>), over the Stride and the attack's tokens.
    /// </summary>
    private static double ApproachValue(
        AiContext context, Unit self, GridPath goal, IReadOnlyList<AbilityDefinition> abilities)
    {
        var end = goal.Cells[^1];
        var value = AiTactics.Enemies(context, self)
            .Where(e => Octagonal.Distance(e.Position, end) <= 1)
            .SelectMany(e => abilities.Select(a => AiScoring.AttackValue(context, self, e, a)))
            .DefaultIfEmpty(0)
            .Max();
        var tokens = (goal.Cells.Count > 1 ? 1 : 0) + abilities.Select(self.TokenCost).DefaultIfEmpty(1).Min();
        return value / Math.Max(1, tokens);
    }

    private static IEnumerable<GridPos> Neighbours(GridMap map, GridPos center)
    {
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                var cell = center.Offset(dx, dy);
                if ((dx != 0 || dy != 0) && map.Contains(cell))
                {
                    yield return cell;
                }
            }
        }
    }
}
