using Crpg.Core.Dice;

namespace Crpg.Core.Items;

/// <summary>Rolls <paramref name="Amount"/> and heals the user that much HP, up to its maximum (Healing Potion: 1d4 / 2d4 / 3d4).</summary>
public sealed record HealEffect(DiceExpression Amount) : ConsumableEffect;
