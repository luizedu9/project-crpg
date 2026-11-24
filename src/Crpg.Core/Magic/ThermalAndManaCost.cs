using Crpg.Core.Battle.Validation;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Pay body heat or cold, and <paramref name="Mana"/> mana (MAGIC_SPEC §4.2). <paramref name="Thermal"/> &gt; 0 pays that
/// much heat: the caster needs thermal ≥ +Thermal and moves Thermal toward 0 (Fireball +4: +5 → +1); &lt; 0 pays cold
/// (Ice Wall −4: needs ≤ −4, −6 → −2). Refusals: <c>TooCold</c> / <c>TooWarm</c>, then <c>NotEnoughResources</c> for mana.
/// A spell with this cost has no thermal consequence (<see cref="SpellDefinition.CasterThermal"/> 0).
/// </summary>
public sealed record ThermalAndManaCost(int Thermal, int Mana) : EnergyCost
{
    /// <inheritdoc />
    public override CostPlan Plan(Unit caster)
    {
        ArgumentNullException.ThrowIfNull(caster);
        var value = caster.Thermal.Value;
        if (Thermal > 0 && value < Thermal)
        {
            return CostPlan.Refuse(ValidationReason.TooCold);
        }

        if (Thermal < 0 && value > Thermal)
        {
            return CostPlan.Refuse(ValidationReason.TooWarm);
        }

        var mana = Energy.GiveMana(caster, Mana);
        return mana.IsAffordable ? CostPlan.Pay([new PoolChange(PoolKind.Thermal, -Thermal), .. mana.Changes]) : mana;
    }
}
