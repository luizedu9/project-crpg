using Crpg.Core.Battle;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// <paramref name="Mana"/> mana and <b>Draw</b> <paramref name="Draw"/> (Rulebook §9.7): one
/// <paramref name="ConditionId"/> (Charged) from each of <paramref name="Draw"/> different units — the caster or any living
/// unit (any side, not an object) within <paramref name="Reach"/> cells, no line of sight needed. The caster may pick the
/// payers (by their cells); the rest come in the suggested order (<see cref="Sources"/>: its own, then the nearest ally's,
/// then the nearest enemy's — a Reaction's order). A target whose Charged the same spell spends can't also pay (the
/// <c>spent</c> unit of <see cref="Plan(Unit, IReadOnlyBattleState, IReadOnlyList{GridPos}, Unit)"/>). Refusals:
/// <c>NoChargeToSpend</c>, then <c>NotEnoughResources</c> for mana.
/// </summary>
public sealed record ChargeCost(int Mana, int Draw = 1, string ConditionId = "charged", int Reach = 2) : EnergyCost
{
    /// <summary>
    /// A Waves area spell (Rulebook §9.7, §15): the units in its own area can pay the Draw too, whatever their distance
    /// (<c>Waves.AreaUnits</c>). Before the target is known (no area given), any Charged unit on the map counts.
    /// </summary>
    /// <remarks>Waves draws are never picked: <see cref="Nearest"/>.</remarks>
    public bool FromArea { get; init; }

    /// <summary>
    /// Draw every charge (Capacitor, Rulebook §14): every Charged unit in reach pays, no picking; the spell needs at least
    /// <see cref="Draw"/> of them.
    /// </summary>
    public bool All { get; init; }

    /// <summary>
    /// Every Waves spell (Rulebook §9.7, §15): the Draw takes the Charged units nearest the caster, any side (the caster
    /// itself first, at distance 0), and the caster can't pick them.
    /// </summary>
    public bool Nearest { get; init; }

    /// <summary>The mana part only: the Draw needs the battle (<see cref="Plan(Unit, IReadOnlyBattleState)"/>).</summary>
    public override CostPlan Plan(Unit caster) => Energy.GiveMana(caster, Mana);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state) => Plan(caster, state, [], null);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state, IReadOnlyList<GridPos> chosen) =>
        Plan(caster, state, chosen, null);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state, IReadOnlyList<GridPos> chosen, Unit? spent) =>
        Plan(caster, state, chosen, spent, null);

    /// <summary>
    /// The plan with <paramref name="area"/>, the units of the spell's own area (<see cref="FromArea"/>; null: not known
    /// yet).
    /// </summary>
    public CostPlan Plan(
        Unit caster,
        IReadOnlyBattleState state,
        IReadOnlyList<GridPos> chosen,
        Unit? spent,
        IReadOnlyCollection<Unit>? area)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(chosen);
        var sources = Sources(state, caster, spent, area);
        var payers = (Nearest ? [] : chosen)
            .Select(cell => sources.FirstOrDefault(u => u.Position == cell))
            .OfType<Unit>()
            .Concat(sources)
            .Distinct()
            .Take(All ? int.MaxValue : Draw)
            .ToList();
        if (payers.Count < Draw)
        {
            return CostPlan.Refuse(ValidationReason.NoChargeToSpend);
        }

        var mana = Energy.GiveMana(caster, Mana);
        return mana.IsAffordable
            ? mana with { SpentConditions = payers.Select(u => (u.Id, ConditionId)).ToList() }
            : mana;
    }

    /// <summary>
    /// The units whose <see cref="ConditionId"/> <paramref name="caster"/> could draw, in the suggested order: itself,
    /// then its allies, then the others — each group nearest first, ties row then column (<see cref="Nearest"/>: itself,
    /// then every other unit nearest first, any side); never
    /// <paramref name="spent"/> (a target whose Charged the spell spends). With <see cref="FromArea"/>, the units of
    /// <paramref name="area"/> too (every unit when it is null).
    /// </summary>
    public IReadOnlyList<Unit> Sources(
        IReadOnlyBattleState state, Unit caster, Unit? spent = null, IReadOnlyCollection<Unit>? area = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        return state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.HasCondition(ConditionId) && u.Id != spent?.Id
                && (Octagonal.Distance(caster.Position, u.Position) <= Reach
                    || (FromArea && (area is null || area.Any(a => a.Id == u.Id)))))
            .OrderBy(u => u.Id == caster.Id ? 0 : Nearest || u.Faction == caster.Faction ? 1 : 2)
            .ThenBy(u => Octagonal.Distance(caster.Position, u.Position))
            .ThenBy(u => u.Position.Y)
            .ThenBy(u => u.Position.X)
            .ToList();
    }
}
