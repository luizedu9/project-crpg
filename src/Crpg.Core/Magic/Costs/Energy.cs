using Crpg.Core.Battle.Validation;
using Crpg.Core.Conditions;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>Whether a unit can give an amount of an energy kind, and the pool change that would be (Rulebook §9.5).</summary>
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
            EnergyKind.Heat => unit.HasPool(PoolKind.Heat) && unit.Heat.Value >= amount
                ? CostPlan.Pay(new PoolChange(PoolKind.Heat, -amount))
                : CostPlan.Refuse(ValidationReason.NotEnoughResources),
            EnergyKind.Catalyst or EnergyKind.Solvent or EnergyKind.Precipitate => GiveComponent(unit, Pool(kind), amount),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown energy kind."),
        };
    }

    /// <summary>
    /// The pool change for paying <paramref name="mana"/>. With less Mana than that, the cast is with HP (Rulebook §9.3):
    /// the plan pays <see cref="CostPlan.Hp"/> = the full cost × (Corruption + 1) and no Mana; refused
    /// (<see cref="ValidationReason.NotEnoughResources"/>) when that would bring the unit to 0 HP or less.
    /// </summary>
    public static CostPlan GiveMana(Unit unit, int mana)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentOutOfRangeException.ThrowIfNegative(mana);
        if (unit.Mana.Value >= mana)
        {
            return CostPlan.Pay(new PoolChange(PoolKind.Mana, -mana));
        }

        var hp = mana * (ConditionRules.Corruption(unit.Conditions) + 1);
        return unit.Hp > hp
            ? CostPlan.Pay() with { Hp = hp }
            : CostPlan.Refuse(ValidationReason.NotEnoughResources);
    }

    /// <summary>The pool a component energy kind drains.</summary>
    public static PoolKind Pool(EnergyKind kind) => kind switch
    {
        EnergyKind.Kinetic => PoolKind.Kinetic,
        EnergyKind.Heat => PoolKind.Heat,
        EnergyKind.Catalyst => PoolKind.Catalyst,
        EnergyKind.Solvent => PoolKind.Solvent,
        EnergyKind.Precipitate => PoolKind.Precipitate,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown energy kind."),
    };

    /// <summary>
    /// The pool change for giving <paramref name="amount"/> of a component (Rulebook §9.8); refused
    /// (<see cref="ValidationReason.NotEnoughComponents"/>) without the pools or with too few.
    /// </summary>
    private static CostPlan GiveComponent(Unit unit, PoolKind pool, int amount) =>
        amount == 0 ? CostPlan.Pay()
        : unit.HasPool(pool) && unit.Pool(pool).Value >= amount ? CostPlan.Pay(new PoolChange(pool, -amount))
        : CostPlan.Refuse(ValidationReason.NotEnoughComponents);

    /// <summary>A cost of several parts: <paramref name="first"/>'s pool changes, then the Mana part's (HP included).</summary>
    internal static CostPlan Combine(IEnumerable<PoolChange> first, CostPlan mana) =>
        mana.IsAffordable ? mana with { Changes = [.. first, .. mana.Changes] } : mana;
}
