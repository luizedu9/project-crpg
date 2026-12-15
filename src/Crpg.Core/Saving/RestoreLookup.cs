using Crpg.Core.Battle;
using Crpg.Core.Conditions;
using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Saving;

/// <summary>
/// How a restore finds the content a snapshot names (PROJECT_SPEC §4.11): through the <see cref="SaveAliases"/>, and
/// leniently — an item, condition or unit the content no longer has is left out with a warning instead of failing the
/// load. Each warning is given once.
/// </summary>
internal sealed class RestoreLookup(
    BattleState state, Func<string, ItemDefinition?> items, SaveAliases aliases, ICollection<string> warnings)
{
    private readonly HashSet<string> _warned = new(StringComparer.Ordinal);

    /// <summary>The state being restored.</summary>
    internal BattleState State => state;

    /// <summary>The current id of the unit saved as <paramref name="id"/>.</summary>
    internal UnitId Id(string id) => new(aliases.Unit(id));

    /// <summary>The unit saved as <paramref name="id"/>; null (no warning) when it is not on the map.</summary>
    internal UnitId? Known(string id) => state.FindUnit(Id(id))?.Id;

    /// <summary>The current id of the item saved as <paramref name="id"/>; null (warned) when the content has none.</summary>
    internal string? ItemId(string id) => Item(id)?.Id;

    /// <summary>The stack of the item saved as <paramref name="id"/>; null (warned) when the content has no such item.</summary>
    internal ItemStack? Stack(string id, int quantity) => Item(id) is { } item ? new ItemStack(item, quantity) : null;

    /// <summary>
    /// The condition on <paramref name="bearer"/> saved as <paramref name="saved"/>; null (warned) when the rules have no
    /// such condition. A clock unit no longer on the map gives way to the bearer.
    /// </summary>
    internal ActiveCondition? Condition(ConditionSnapshot saved, Unit bearer)
    {
        var id = aliases.Condition(saved.Id);
        var definition = state.Rules.Conditions.All.FirstOrDefault(c => c.Id == id);
        if (definition is null)
        {
            Warn($"The condition '{saved.Id}' no longer exists; removed from {bearer.Definition.Name}.");
            return null;
        }

        return new ActiveCondition(definition, saved.TurnsLeft, saved.AppliedThisTurn)
        {
            Clock = Known(saved.Clock) ?? bearer.Id,
            Stacks = saved.Stacks,
            SourceMight = saved.SourceMight,
            DiceSteps = saved.DiceSteps,
        };
    }

    /// <summary>Records <paramref name="warning"/> unless it was given already.</summary>
    internal void Warn(string warning)
    {
        if (_warned.Add(warning))
        {
            warnings.Add(warning);
        }
    }

    private ItemDefinition? Item(string id)
    {
        var item = items(aliases.Item(id));
        if (item is null)
        {
            Warn($"The item '{id}' no longer exists; removed.");
        }

        return item;
    }
}
