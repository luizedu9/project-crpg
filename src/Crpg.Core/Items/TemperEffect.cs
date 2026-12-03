namespace Crpg.Core.Items;

/// <summary>
/// The user's Thermal moves up to <paramref name="Amount"/> toward 0 (Tempering Draught, Rulebook §8.4). In combat only;
/// not at Thermal 0.
/// </summary>
public sealed record TemperEffect(int Amount) : ConsumableEffect;
