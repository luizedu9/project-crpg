using Crpg.Core.Battle.Commands;
using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// Wraps a brain so the unit first uses consumables from its bag (PROJECT_SPEC §4.8, Rulebook §8). Healing comes first, then mana; each
/// pool decides on its own:
/// <list type="bullet">
/// <item>Emergency — the pool is at or below <see cref="EmergencyPercent"/>% of its max (a 12 HP Ash-Kin Marauder at 2 HP): use the
/// smallest item whose highest roll covers what is missing, or the biggest one if none covers it (some may be wasted).</item>
/// <item>Otherwise, only when nothing would be wasted — what is missing is at least the item's highest roll (a Small
/// Vitality Salve, <c>1d4</c>, once 4+ HP are missing) — the biggest such item.</item>
/// </list>
/// It is asked again after every use, so a badly hurt unit may use several in one turn. Then the wrapped brain decides.
/// </summary>
public sealed class ConsumableBrain(IAiBrain inner) : IAiBrain
{
    /// <summary>At or below this share of its max (in percent), a pool is an emergency.</summary>
    public const int EmergencyPercent = 20;

    /// <summary>The brain that acts once no consumable qualifies.</summary>
    public IAiBrain Inner { get; } = inner ?? throw new ArgumentNullException(nameof(inner));

    /// <inheritdoc />
    public ICommand ChooseNext(AiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Choose(context, context.Self) ?? Inner.ChooseNext(context);
    }

    /// <summary>The consumable to use now (heals first, then mana), or null.</summary>
    internal static ICommand? Choose(AiContext context, Unit self)
    {
        var items = self.Inventory.Bag.Select(s => s.Item).OfType<ConsumableDefinition>().ToList();
        return Pick(context, self, items, self.Hp, self.MaxHp, e => (e as HealEffect)?.Amount)
            ?? Pick(context, self, items, self.Mana.Value, self.Mana.Max, e => (e as RestoreManaEffect)?.Mana);
    }

    /// <summary>
    /// The item to use for one pool (<paramref name="current"/> of <paramref name="max"/>) among the consumables whose
    /// effect on that pool <paramref name="restores"/> finds; null when none should be used now.
    /// </summary>
    private static ICommand? Pick(
        AiContext context,
        Unit self,
        IReadOnlyList<ConsumableDefinition> items,
        int current,
        int max,
        Func<ConsumableEffect, Dice.DiceExpression?> restores)
    {
        var missing = max - current;
        if (max <= 0 || missing <= 0)
        {
            return null;
        }

        var usable = items
            .Select(item => (Item: item, Top: item.Effects.Select(restores).OfType<Dice.DiceExpression>().Sum(d => d.Max)))
            .Where(c => c.Top > 0)
            .Select(c => (c.Item, c.Top, Command: (ICommand)new UseItemCommand(self.Id, c.Item.Id)))
            .Where(c => context.Validate(c.Command).IsValid)
            .ToList();
        var emergency = current * 100 <= max * EmergencyPercent;
        var choice = emergency
            ? usable.Where(c => c.Top >= missing).OrderBy(c => c.Top).ThenBy(c => c.Item.Id, StringComparer.Ordinal)
                .Concat(usable.OrderByDescending(c => c.Top).ThenBy(c => c.Item.Id, StringComparer.Ordinal))
            : usable.Where(c => c.Top <= missing).OrderByDescending(c => c.Top).ThenBy(c => c.Item.Id, StringComparer.Ordinal);
        return choice.Select(c => c.Command).FirstOrDefault();
    }
}
