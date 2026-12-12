namespace Crpg.Core.Magic;

/// <summary>
/// Transpose (Rulebook §17): the water, oil or ice field at the target (the option picks which when the cell holds
/// several) moves. The chosen cells (<see cref="ICellChoice"/>, up to <paramref name="MaxCells"/>, one connected group
/// within <paramref name="Reach"/> of the caster, walkable, no object, not already holding that state) receive it; as many
/// of the field's cells, nearest the target first, are left clean. No roll.
/// </summary>
public sealed record TransposeEffect(int MaxCells = 6, int Reach = 6) : SpellEffect, ICellChoice;
