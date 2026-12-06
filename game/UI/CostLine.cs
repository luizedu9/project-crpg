using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Game.UI;

/// <summary>
/// What using an ability takes, in the one order every ability tooltip shows it (after the name): the turn resource
/// (<paramref name="Turn"/>: <paramref name="Tokens"/> action tokens, or the reaction), then <paramref name="Mana"/>, then the other resources —
/// <paramref name="Kinetic"/>, one <paramref name="Ammunition"/> and the <paramref name="Heat"/> paid (Rulebook §9.5), then
/// the <paramref name="Charged"/> an Electric or Waves spell draws (Rulebook §9.7) and the
/// <paramref name="Catalyst"/>, <paramref name="Solvent"/> and <paramref name="Precipitate"/> a Chemistry spell spends
/// (Rulebook §9.8), and the
/// <paramref name="Hp"/> paid instead of the Mana when casting with HP (Rulebook §9.3). Zero /
/// null = not needed.
/// <paramref name="KineticAtLeast"/>: the kinetic is a minimum (the spell spends all of it; shown <c>4+</c>).
/// </summary>
public sealed record CostLine(
    AbilityCost Turn,
    int Tokens = 0,
    int Mana = 0,
    int Kinetic = 0,
    bool KineticAtLeast = false,
    AmmoType? Ammunition = null,
    int Heat = 0,
    int Hp = 0,
    int Charged = 0,
    int Catalyst = 0,
    int Solvent = 0,
    int Precipitate = 0)
{
    /// <summary>
    /// The cost of <paramref name="ability"/> for <paramref name="caster"/>: what it would pay now when it can, otherwise
    /// the spell's listed amounts (a refill spell's cheaper form while another school helps, Rulebook §16).
    /// </summary>
    public static CostLine For(AbilityDefinition ability, Unit caster, IReadOnlyBattleState? state = null)
    {
        ArgumentNullException.ThrowIfNull(ability);
        ArgumentNullException.ThrowIfNull(caster);
        var tokens = state is null ? caster.TokenCost(ability) : caster.TokenCost(ability, state);
        var line = new CostLine(ability.Cost, tokens, Ammunition: ability.Ammunition);
        if (ability.Spell is not { } spell)
        {
            return line;
        }

        var plan = state is null ? spell.Cost.Plan(caster) : spell.Cost.Plan(caster, state);
        if (plan.IsAffordable && (state is not null || spell.Cost is not ChargeCost))
        {
            return line with
            {
                Mana = -plan.Changes.Where(c => c.Pool == PoolKind.Mana).Sum(c => c.Delta),
                Kinetic = -plan.Changes.Where(c => c.Pool == PoolKind.Kinetic).Sum(c => c.Delta),
                Heat = -plan.Changes.Where(c => c.Pool == PoolKind.Heat).Sum(c => c.Delta),
                Charged = plan.SpentConditions.Count,
                Catalyst = -plan.Changes.Where(c => c.Pool == PoolKind.Catalyst).Sum(c => c.Delta),
                Solvent = -plan.Changes.Where(c => c.Pool == PoolKind.Solvent).Sum(c => c.Delta),
                Precipitate = -plan.Changes.Where(c => c.Pool == PoolKind.Precipitate).Sum(c => c.Delta),
                Hp = plan.Hp,
            };
        }

        var cost = spell.Cost is DiscountedCost discounted
            ? state is null ? discounted.Full : discounted.Pick(caster, state)
            : spell.Cost;
        return cost switch
        {
            ManaCost c => line with { Mana = c.Mana },
            ResourceAndManaCost { Kind: EnergyKind.Heat } c => line with { Mana = c.Mana, Heat = c.Amount },
            ResourceAndManaCost c => line with { Mana = c.Mana, Kinetic = c.Amount },
            AllKineticAndManaCost c => line with { Mana = c.Mana, Kinetic = c.Minimum, KineticAtLeast = true },
            ChargeCost c => line with { Mana = c.Mana, Charged = c.Draw },
            ComponentCost c => line with
            {
                Mana = c.Mana, Catalyst = c.Catalyst, Solvent = c.Solvent, Precipitate = c.Precipitate,
            },
            _ => line,
        };
    }
}
