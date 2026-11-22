namespace Crpg.Core.Units;

/// <summary>
/// A unit's four attributes (ATTRIBUTES_SPEC §1), each 0..<c>AttributeRules.Max</c>: Might (damage, melee defense,
/// kinetic), Finesse (attack rolls, ranged defense, initiative), Intellect (condition duration, mana) and Resilience
/// (HP, thermal range).
/// </summary>
public readonly record struct Attributes(int Might, int Finesse, int Intellect, int Resilience)
{
    /// <summary>Points spent in total.</summary>
    public int Total => Might + Finesse + Intellect + Resilience;

    /// <summary>All four values in order (Might, Finesse, Intellect, Resilience).</summary>
    public IReadOnlyList<int> Values => [Might, Finesse, Intellect, Resilience];
}
