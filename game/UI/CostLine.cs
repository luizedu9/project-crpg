using Crpg.Core.Abilities;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Game.UI;

/// <summary>
/// What using an ability takes, in the one order every ability tooltip shows it (after the name): the turn resource
/// (<paramref name="Turn"/>: action, bonus action or reaction), then <paramref name="Mana"/>, then the other resources —
/// <paramref name="Kinetic"/>, one <paramref name="Ammunition"/> and the <paramref name="Thermal"/> paid (+4 = 4 heat,
/// −4 = 4 cold; MAGIC_SPEC §4.2). Zero / null = not needed.
/// <paramref name="KineticAtLeast"/>: the kinetic is a minimum (the spell spends all of it; shown <c>4+</c>).
/// </summary>
public sealed record CostLine(
    AbilityCost Turn,
    int Mana = 0,
    int Kinetic = 0,
    bool KineticAtLeast = false,
    AmmoType? Ammunition = null,
    int Thermal = 0)
{
    /// <summary>
    /// The cost of <paramref name="ability"/> for <paramref name="caster"/>: what it would pay now when it can, otherwise
    /// the spell's listed amounts.
    /// </summary>
    public static CostLine For(AbilityDefinition ability, Unit caster)
    {
        ArgumentNullException.ThrowIfNull(ability);
        ArgumentNullException.ThrowIfNull(caster);
        var line = new CostLine(ability.Cost, Ammunition: ability.Ammunition);
        if (ability.Spell is not { } spell)
        {
            return line;
        }

        line = line with { Thermal = spell.Cost is ThermalAndManaCost paid ? paid.Thermal : 0 };
        var plan = spell.Cost.Plan(caster);
        if (plan.IsAffordable)
        {
            return line with
            {
                Mana = -plan.Changes.Where(c => c.Pool == PoolKind.Mana).Sum(c => c.Delta),
                Kinetic = -plan.Changes.Where(c => c.Pool == PoolKind.Kinetic).Sum(c => c.Delta),
            };
        }

        return spell.Cost switch
        {
            ManaCost c => line with { Mana = c.Mana },
            ThermalAndManaCost c => line with { Mana = c.Mana },
            ResourceAndManaCost c => line with { Mana = c.Mana, Kinetic = c.Amount },
            AllKineticAndManaCost c => line with { Mana = c.Mana, Kinetic = c.Minimum, KineticAtLeast = true },
            _ => line,
        };
    }
}
