using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// A cost with a cheaper form (Refine: 3 Mana, or 1 near heat; Rulebook §16): <paramref name="Cheap"/> while
/// <see cref="Discounts.Applies"/> holds for <paramref name="When"/>, <paramref name="Full"/> otherwise (and without a
/// battle to read).
/// </summary>
public sealed record DiscountedCost(EnergyCost Full, EnergyCost Cheap, CostDiscount When) : EnergyCost
{
    /// <inheritdoc />
    public override CostPlan Plan(Unit caster) => Full.Plan(caster);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state) => Pick(caster, state).Plan(caster, state);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state, IReadOnlyList<GridPos> chosen) =>
        Pick(caster, state).Plan(caster, state, chosen);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state, IReadOnlyList<GridPos> chosen, Unit? spent) =>
        Pick(caster, state).Plan(caster, state, chosen, spent);

    /// <summary>The form that applies to <paramref name="caster"/> now.</summary>
    public EnergyCost Pick(Unit caster, IReadOnlyBattleState state) =>
        Discounts.Applies(state, caster, When) ? Cheap : Full;
}
