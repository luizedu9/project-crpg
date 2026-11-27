namespace Crpg.Core.Units;

/// <summary>
/// A unit's four attributes (Rulebook §3), each 0..<c>AttributeRules.Max</c>: Might (damage, healing,
/// kinetic), Finesse (attack rolls, Stride, initiative), Intellect (spell attack rolls, mana) and Resilience (HP,
/// thermal range).
/// </summary>
public readonly record struct Attributes(int Might, int Finesse, int Intellect, int Resilience)
{
    /// <summary>Points spent in total.</summary>
    public int Total => Might + Finesse + Intellect + Resilience;

    /// <summary>All four values in order (Might, Finesse, Intellect, Resilience).</summary>
    public IReadOnlyList<int> Values => [Might, Finesse, Intellect, Resilience];
}
