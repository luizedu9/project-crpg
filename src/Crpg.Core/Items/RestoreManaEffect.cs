namespace Crpg.Core.Items;

/// <summary>Gives the user <paramref name="Mana"/> mana, up to its maximum (Mana Crystal: 2 / 4 / 6).</summary>
public sealed record RestoreManaEffect(int Mana) : ConsumableEffect;
