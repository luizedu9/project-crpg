using Crpg.Core.Abilities;
using Crpg.Core.Items;

namespace Crpg.Core.Units;

/// <summary>The Elite template (Rulebook §19): a stronger version of any non-hero creature.</summary>
public static class EliteTemplate
{
    /// <summary>
    /// <paramref name="creature"/> as an Elite: total HP × 2.5 rounded up (Resilience, and so the Thermal limit, unchanged
    /// — the base HP absorbs the difference), Defense +1, +1 flat to every damage roll, and <paramref name="extraItem"/>
    /// (a Standard Vitality Salve) in its bag, XP reward × 2. Name and id are marked (<see cref="EliteRules"/>).
    /// </summary>
    public static UnitDefinition Apply(UnitDefinition creature, ItemDefinition extraItem, RulesConfig? rules = null)
    {
        ArgumentNullException.ThrowIfNull(creature);
        ArgumentNullException.ThrowIfNull(extraItem);
        rules ??= RulesConfig.Default;
        var elite = rules.Elite;
        var fromResilience = creature.Attributes.Resilience * rules.Attributes.HpPerResilience;
        var total = creature.MaxHp + fromResilience;
        var eliteTotal = ((total * elite.HpPercent) + 99) / 100;
        var items = creature.Items.ToList();
        var index = items.FindIndex(s => s.Id == extraItem.Id);
        if (index >= 0)
        {
            items[index] = items[index] with { Quantity = items[index].Quantity + 1 };
        }
        else
        {
            items.Add(new ItemStack(extraItem));
        }

        return creature with
        {
            Id = creature.Id + elite.IdSuffix,
            Name = elite.NamePrefix + creature.Name,
            MaxHp = eliteTotal - fromResilience,
            Defense = creature.Defense + elite.DefenseBonus,
            Items = items,
            FlatDamageBonus = creature.FlatDamageBonus + elite.DamageBonus,
            XpReward = creature.XpReward * elite.XpMultiplier,
        };
    }
}
