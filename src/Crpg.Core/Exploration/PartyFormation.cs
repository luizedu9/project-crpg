namespace Crpg.Core.Exploration;

/// <summary>How a linked party walks behind its leader outside combat (Rulebook §18).</summary>
public enum PartyFormation
{
    /// <summary>Single file: each hero walks the cells of the one ahead.</summary>
    Line,

    /// <summary>
    /// Two abreast: the leader in front on the left, the next hero beside it, the others in rows of two behind (front =
    /// the leader's facing, a diagonal facing rounded to the cardinal before it). A hero whose cell is a wall or taken by
    /// someone outside the party falls back to its place in the line.
    /// </summary>
    Box,
}
