namespace Crpg.Core.Magic;

/// <summary>
/// Exchange (Rulebook §17): the cast's option names a condition held in its area (not one of <see cref="Excluded"/>).
/// The units holding it lose it (an enemy only on a Hit); the chosen cells' units (<see cref="ICellChoice"/>, in pick
/// order) gain it, up to as many as lost it, each with a loser's remaining turns on its own clock (an enemy only on a
/// Hit). None chosen: nobody gains it.
/// </summary>
public sealed record ExchangeEffect : SpellEffect, ICellChoice
{
    /// <summary>Conditions it can't move: Corruption, Levitated and Buoyant (the zone's), steam's Blind.</summary>
    public IReadOnlyList<string> Excluded { get; init; } = ["corruption", "levitated", "lightened", "blind"];

    /// <inheritdoc/>
    public int MaxCells => 99;
}
