using Crpg.Core.Battle.Validation;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>Whether a unit can give an amount of an energy kind, and the pool change that would be (MAGIC_SPEC §4.1).</summary>
public static class Energy
{
    /// <summary>The pool change for giving <paramref name="amount"/> of <paramref name="kind"/>, or the refusal reason.</summary>
    public static CostPlan Give(Unit unit, EnergyKind kind, int amount)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        return kind switch
        {
            EnergyKind.Kinetic => unit.Kinetic.Value >= amount
                ? CostPlan.Pay(new PoolChange(PoolKind.Kinetic, -amount))
                : CostPlan.Refuse(ValidationReason.NotEnoughResources),
            EnergyKind.Heat => unit.Thermal.CanAdd(-amount)
                ? CostPlan.Pay(new PoolChange(PoolKind.Thermal, -amount))
                : CostPlan.Refuse(ValidationReason.TooColdToGiveHeat),
            EnergyKind.Cold => unit.Thermal.CanAdd(amount)
                ? CostPlan.Pay(new PoolChange(PoolKind.Thermal, amount))
                : CostPlan.Refuse(ValidationReason.TooHotToGiveCold),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown energy kind."),
        };
    }

    /// <summary>The pool change for paying <paramref name="mana"/>, or <see cref="ValidationReason.NotEnoughResources"/>.</summary>
    public static CostPlan GiveMana(Unit unit, int mana)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentOutOfRangeException.ThrowIfNegative(mana);
        return unit.Mana.Value >= mana
            ? CostPlan.Pay(new PoolChange(PoolKind.Mana, -mana))
            : CostPlan.Refuse(ValidationReason.NotEnoughResources);
    }
}
