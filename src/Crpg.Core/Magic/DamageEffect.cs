using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Damage the target by <paramref name="Damage"/> + the caster's Might (dice rolled twice on a critical, bonus once; at
/// least 1; <see cref="AddsMight"/> false: the dice alone — Conflagration, Rulebook §12). With a
/// <see cref="BoostCondition"/>, a target holding it takes <see cref="BoostedDamage"/> instead (Crush: 3d6 against a
/// Heavy target, Rulebook §11).
/// </summary>
public sealed record DamageEffect(DiceExpression Damage) : SpellEffect
{
    /// <summary>The caster's Might is added (Rulebook §2.3); false for a "no Might" spell (Conflagration).</summary>
    public bool AddsMight { get; init; } = true;

    /// <summary>The condition that raises the dice; null = none.</summary>
    public string? BoostCondition { get; init; }

    /// <summary>The dice against a target with <see cref="BoostCondition"/>.</summary>
    public DiceExpression? BoostedDamage { get; init; }

    /// <summary>
    /// An object takes this many times the rolled damage, before its Resistance or Vulnerability (Acid Flask: 2, Rulebook §16);
    /// 1 = normal.
    /// </summary>
    public int ObjectMultiplier { get; init; } = 1;

    /// <summary>The dice against <paramref name="target"/>.</summary>
    public DiceExpression DiceFor(Unit target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return BoostCondition is { } boost && BoostedDamage is { } boosted && target.HasCondition(boost) ? boosted : Damage;
    }
}
