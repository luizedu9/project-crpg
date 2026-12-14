using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// A weapon that runs on charge (the Electric Wand, Rulebook §8): each use spends one Charged — the user's own, else the
/// nearest Charged unit within <see cref="AbilityDefinition.ChargeReach"/> (any side; ties: allies, then row, then column).
/// </summary>
public static class ChargedWeapon
{
    private const string Charged = "charged";

    /// <summary>The unit whose Charged <paramref name="user"/>'s <paramref name="ability"/> would spend; null if none.</summary>
    public static Unit? Source(IReadOnlyBattleState state, Unit user, AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(ability);
        if (ability.ChargeReach is not { } reach)
        {
            return null;
        }

        return state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.HasCondition(Charged)
                && Octagonal.Distance(user.Position, u.Position) <= reach)
            .OrderBy(u => u.Id == user.Id ? 0 : 1)
            .ThenBy(u => Octagonal.Distance(user.Position, u.Position))
            .ThenBy(u => u.Faction == user.Faction ? 0 : 1)
            .ThenBy(u => u.Position.Y)
            .ThenBy(u => u.Position.X)
            .FirstOrDefault();
    }

    /// <summary>Spends the charge <paramref name="ability"/> runs on (not in god mode, PROJECT_SPEC §4.12).</summary>
    internal static void Spend(BattleState state, Unit user, AbilityDefinition ability, List<IBattleEvent> events)
    {
        if (user.GodMode || Source(state, user, ability) is not { } source)
        {
            return;
        }

        var condition = source.Conditions.First(c => c.Definition.Id == Charged).Definition;
        source.RemoveCondition(Charged);
        events.Add(new ConditionRemoved(source.Id, condition.Id, condition.Name));
    }
}
