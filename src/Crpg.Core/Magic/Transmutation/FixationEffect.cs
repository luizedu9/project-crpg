using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Fixation (Rulebook §17): the chemical states on the chosen cells of its area are removed (none chosen: every one) —
/// <paramref name="Conditions"/> on units, oil, a Toxic Cloud (the whole connected cloud, counted once). One torn out of
/// an enemy is rolled for: on a Hit it goes and the enemy takes <paramref name="Damage"/> + Might Chemical; on a Graze or
/// Miss it stays. The caster gains 1 Precipitate per 2 removed, at most <paramref name="MaxPrecipitate"/>.
/// </summary>
public sealed record FixationEffect(DiceExpression Damage, int MaxPrecipitate = 2) : SpellEffect, ICellChoice
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Damage = Damage.Stepped(steps, sidesPerStep) };

    /// <summary>The conditions it removes from units.</summary>
    public IReadOnlyList<string> Conditions { get; init; } = ["corroded", "unstable"];

    /// <inheritdoc/>
    public int MaxCells => 99;
}
