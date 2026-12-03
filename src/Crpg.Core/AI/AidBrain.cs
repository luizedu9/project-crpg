using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// Wraps a hero's brain so it helps Downed allies first (Rulebook §3.3; PROJECT_SPEC §4.8). Allies are taken lowest
/// Bleeding first, unstabilized before stabilized. Beside one, the hero uses Administer (it carries a salve) or else
/// Stabilize (the ally still bleeds); otherwise it walks to the cheapest cell beside one it can still help on arrival
/// (tokens kept for the aid). An ally already stabilized is only worth a salve. Then the wrapped brain decides.
/// </summary>
public sealed class AidBrain(IAiBrain inner) : IAiBrain
{
    /// <summary>The brain that acts once no Downed ally needs (or can get) help.</summary>
    public IAiBrain Inner { get; } = inner ?? throw new ArgumentNullException(nameof(inner));

    /// <inheritdoc />
    public ICommand ChooseNext(AiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Choose(context, context.Self) ?? Inner.ChooseNext(context);
    }

    /// <summary>The aid (or the walk toward it) to do now, or null.</summary>
    internal static ICommand? Choose(AiContext context, Unit self)
    {
        var rules = context.State.Rules;
        var allies = context.State.Units
            .Where(u => u.IsDowned && u.Faction == self.Faction && context.State.IsCombatant(u.Id))
            .OrderBy(u => u.IsStabilized)
            .ThenBy(u => u.Bleeding)
            .ThenBy(u => u.Id.Value, StringComparer.Ordinal)
            .ToList();
        foreach (var ally in allies)
        {
            var aids = new[] { rules.Administer, rules.Stabilize }
                .Where(a => self.FindAbility(a.Id) is not null
                    && (a.Aid != AidKind.Administer || Battle.CommandExecutor.BiggestSalve(self) is not null)
                    && (a.Aid != AidKind.Stabilize || !ally.IsStabilized))
                .ToList();
            foreach (var aid in aids)
            {
                ICommand use = new UseAbilityCommand(self.Id, aid.Id, ally.Position);
                if (context.Validate(use).IsValid)
                {
                    return use;
                }
            }

            if (Octagonal.Distance(self.Position, ally.Position) <= 1)
            {
                continue; // beside it but can't help (no tokens, no salve)
            }

            foreach (var aid in aids)
            {
                var reachable = context.Reachable(reserveTokens: self.TokenCost(aid));
                var beside = reachable.Cells
                    .Where(c => Octagonal.Distance(c, ally.Position) == 1)
                    .OrderBy(reachable.CostTo)
                    .ThenBy(c => c.Y)
                    .ThenBy(c => c.X)
                    .Cast<GridPos?>()
                    .FirstOrDefault();
                if (beside is { } cell)
                {
                    ICommand move = new MoveCommand(self.Id, cell);
                    if (context.Validate(move).IsValid)
                    {
                        return move;
                    }
                }
            }
        }

        return null;
    }
}
