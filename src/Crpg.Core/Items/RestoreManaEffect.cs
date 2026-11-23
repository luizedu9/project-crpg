using Crpg.Core.Dice;

namespace Crpg.Core.Items;

/// <summary>Rolls <paramref name="Mana"/> and gives the user that much mana, up to its maximum (Mana Crystal: 1d4 / 2d4 / 3d4).</summary>
public sealed record RestoreManaEffect(DiceExpression Mana) : ConsumableEffect;
