namespace Crpg.Core.Items;

/// <summary>
/// The user gains <paramref name="Amount"/> Heat (Tempering Draught, Rulebook §8.4; a gain, §9.5). In combat only; not at
/// maximum Heat or without the Heat pool.
/// </summary>
public sealed record TemperEffect(int Amount) : ConsumableEffect;
