using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Game.UI;

/// <summary>
/// What using an ability takes, in the one order every ability tooltip shows it (after the name): the turn resource
/// (<paramref name="Turn"/>: <paramref name="Tokens"/> action tokens, or the reaction), then <paramref name="Mana"/>, then the other resources —
/// <paramref name="Kinetic"/>, one <paramref name="Ammunition"/> and the <paramref name="Thermal"/> paid (+4 = 4 heat,
/// −4 = 4 cold; Rulebook §9.5), then the <paramref name="Water"/> cells a Flow spell takes (Rulebook §4.9) and the
/// <paramref name="Stone"/> cells a Matter spell takes (Rulebook §16), the <paramref name="Charged"/> a Light spell
/// spends (Rulebook §15), the <paramref name="Rubble"/> Refine harvests and the <paramref name="Reagents"/> a Chemistry
/// spell spends (Rulebook §17), and the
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
    int Thermal = 0,
    int Water = 0,
    int Hp = 0,
    int Stone = 0,
    int Charged = 0,
    int Rubble = 0,
    IReadOnlyList<ReagentCost>? Reagents = null)
{
    /// <summary>
    /// The cost of <paramref name="ability"/> for <paramref name="caster"/>: what it would pay now when it can, otherwise
    /// the spell's listed amounts.
    /// </summary>
    public static CostLine For(AbilityDefinition ability, Unit caster, IReadOnlyBattleState? state = null)
    {
        ArgumentNullException.ThrowIfNull(ability);
        ArgumentNullException.ThrowIfNull(caster);
        var line = new CostLine(ability.Cost, caster.TokenCost(ability), Ammunition: ability.Ammunition);
        if (ability.Spell is not { } spell)
        {
            return line;
        }

        line = line with { Thermal = spell.Cost is ThermalAndManaCost paid ? paid.Thermal : 0 };
        var plan = state is null ? spell.Cost.Plan(caster) : spell.Cost.Plan(caster, state);
        if (plan.IsAffordable && (state is not null || spell.Cost is not (WaterAndManaCost or StoneAndManaCost or ChargedAndManaCost or RubbleAndManaCost)))
        {
            return line with
            {
                Mana = -plan.Changes.Where(c => c.Pool == PoolKind.Mana).Sum(c => c.Delta),
                Kinetic = -plan.Changes.Where(c => c.Pool == PoolKind.Kinetic).Sum(c => c.Delta),
                Water = plan.WaterCells.Count,
                Stone = plan.StoneCells.Count,
                Charged = plan.SpentCondition is null ? 0 : 1,
                Rubble = plan.RubbleCells.Count,
                Reagents = plan.Reagents,
                Hp = plan.Hp,
            };
        }

        return spell.Cost switch
        {
            ManaCost c => line with { Mana = c.Mana },
            ThermalAndManaCost c => line with { Mana = c.Mana },
            ResourceAndManaCost c => line with { Mana = c.Mana, Kinetic = c.Amount },
            AllKineticAndManaCost c => line with { Mana = c.Mana, Kinetic = c.Minimum, KineticAtLeast = true },
            WaterAndManaCost c => line with { Mana = c.Mana, Water = c.Water },
            StoneAndManaCost c => line with { Mana = c.Mana, Stone = c.StoneFor(caster) },
            ChargedAndManaCost c => line with { Mana = c.Mana, Charged = 1 },
            RubbleAndManaCost c => line with { Mana = c.Mana, Rubble = c.Rubble },
            ReagentAndManaCost c => line with { Mana = c.Mana, Reagents = c.Reagents },
            _ => line,
        };
    }
}
