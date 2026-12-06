namespace Crpg.Core.Magic;

/// <summary>
/// Permute (Rulebook §17): the target ally (or the caster) and the chosen allies (<see cref="ICellChoice"/>, within
/// <paramref name="Reach"/> of the caster) swap places in a cycle — the target to the first chosen one's cell, each one to
/// the next's, the last to the target's. A teleport: no Opportunity Attacks; each takes its new cell's ground.
/// </summary>
public sealed record PermuteEffect(int Reach = 8) : SpellEffect, ICellChoice
{
    /// <inheritdoc/>
    public int MaxCells => 99;
}
