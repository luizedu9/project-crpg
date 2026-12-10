using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// Opportunity attacks (Rulebook §6.2): a hostile unit with its reaction and a melee attack strikes a unit that walks out of
/// that attack's reach (range + line of sight). Pushes never provoke; moving inside the reach doesn't either.
/// </summary>
internal static class OpportunityAttacks
{
    /// <summary>
    /// The attack <paramref name="reactor"/> reacts with: its first melee weapon or innate attack against enemies (never a
    /// spell, a thrown weapon or one needing ammunition), else the unarmed Strike of an empty-handed unit (Rulebook §6.2,
    /// §8.1). Null = no opportunity attack (objects; a unit holding only a bow, sling or thrown weapon).
    /// </summary>
    internal static AbilityDefinition? ReactionAttack(Unit reactor) =>
        reactor.Abilities.FirstOrDefault(a => a.IsAttack
            && a.Delivery == Delivery.Melee
            && a.TargetRule == TargetRule.Enemy
            && !a.ConsumesWeapon
            && a.Ammunition is null);

    /// <summary>
    /// The melee attack Momentum Strike swings (Rulebook §10: "needs a melee weapon"): <see cref="ReactionAttack"/>, but
    /// never the unarmed Strike. Null = none.
    /// </summary>
    internal static AbilityDefinition? MeleeWeaponAttack(Unit unit, RulesConfig rules) =>
        ReactionAttack(unit) is { } attack && attack.Id != rules.UnarmedStrike.Id ? attack : null;

    /// <summary>
    /// Opportunity attacks walking <paramref name="path"/> (origin first) would provoke, in path order: for each step,
    /// every hostile unit able to react (reaction left, not Arrested) whose reach holds the cell left but not the next one. A reactor strikes once.
    /// </summary>
    internal static IReadOnlyList<OpportunityThreat> Along(IReadOnlyBattleState state, Unit mover, IReadOnlyList<GridPos> path)
    {
        var reactors = state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.Faction != mover.Faction && u.CanReact
                && Conditions.ConditionRules.AllowsMeleeAttacks(u.Conditions)) // Levitated (Rulebook §7)
            .Select(u => (Unit: u, Ability: ReactionAttack(u)))
            .Where(r => r.Ability is not null)
            .Select(r => (r.Unit, Ability: r.Ability!))
            .ToList();
        var threats = new List<OpportunityThreat>();
        if (!Conditions.ConditionRules.AllowsMeleeAttacks(mover.Conditions))
        {
            return threats; // a Levitated mover can't receive melee attacks (Rulebook §7)
        }

        for (var step = 0; step + 1 < path.Count; step++)
        {
            if (Magic.Tailwind.Shelters(state, mover, path[step]))
            {
                continue; // leaving a cell of its side's Slipstream provokes nothing (Rulebook §13)
            }

            foreach (var (reactor, ability) in reactors)
            {
                if (threats.All(t => t.Reactor != reactor.Id)
                    && Threatens(state.MeleeMap, reactor, ability, path[step])
                    && !Threatens(state.MeleeMap, reactor, ability, path[step + 1]))
                {
                    threats.Add(new OpportunityThreat(reactor.Id, ability.Id, path[step], step));
                }
            }
        }

        return threats;
    }

    /// <summary>
    /// Whether a step of <paramref name="mover"/> (from, to) earns a Stride's Kinetic (Rulebook §9.4): it does unless it
    /// circles an enemy — some visible hostile unit able to make melee attacks has its <see cref="ReactionAttack"/> reach
    /// both cells, whether or not its reaction is spent.
    /// </summary>
    internal static Func<GridPos, GridPos, bool> NotCircling(IReadOnlyBattleState state, Unit mover)
    {
        var enemies = state.Units
            .Where(u => u.IsAlive && !u.IsObject && !u.IsHidden && u.Faction != mover.Faction
                && Conditions.ConditionRules.AllowsMeleeAttacks(u.Conditions))
            .Select(u => (Unit: u, Ability: ReactionAttack(u)))
            .Where(r => r.Ability is not null)
            .Select(r => (r.Unit, Ability: r.Ability!))
            .ToList();
        return (from, to) => !enemies.Any(e =>
            Threatens(state.MeleeMap, e.Unit, e.Ability, from) && Threatens(state.MeleeMap, e.Unit, e.Ability, to));
    }

    private static bool Threatens(GridMap map, Unit reactor, AbilityDefinition ability, GridPos cell) =>
        AbilityTargeting.IsInRange(ability, reactor.Position, cell)
        && (!ability.RequiresLineOfSight || LineOfSight.HasLineOfSight(map, reactor.Position, cell));
}
