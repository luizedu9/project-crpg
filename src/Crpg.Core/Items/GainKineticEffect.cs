namespace Crpg.Core.Items;

/// <summary>
/// The user gains <paramref name="Amount"/> kinetic, a gain (Kinetic Tonic, Rulebook §8.4, §9.4): stops at the maximum,
/// and reaching it makes the user Charged. In combat only; not at maximum kinetic.
/// </summary>
public sealed record GainKineticEffect(int Amount) : ConsumableEffect;
