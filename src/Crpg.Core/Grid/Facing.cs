namespace Crpg.Core.Grid;

/// <summary>The 8 directions a unit can face (EXPLORATION_SPEC §1.3). Screen space: North is up (−Y).</summary>
public enum Facing
{
    /// <summary>Up (0, −1).</summary>
    North,

    /// <summary>Up-right (1, −1).</summary>
    NorthEast,

    /// <summary>Right (1, 0).</summary>
    East,

    /// <summary>Down-right (1, 1).</summary>
    SouthEast,

    /// <summary>Down (0, 1).</summary>
    South,

    /// <summary>Down-left (−1, 1).</summary>
    SouthWest,

    /// <summary>Left (−1, 0).</summary>
    West,

    /// <summary>Up-left (−1, −1).</summary>
    NorthWest,
}

/// <summary>Steps of a <see cref="Facing"/>.</summary>
public static class FacingSteps
{
    private static readonly (int Dx, int Dy)[] Steps = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)];

    /// <summary>The step (dx, dy ∈ {−1, 0, 1}) the facing points along.</summary>
    public static (int Dx, int Dy) Step(this Facing facing) => Steps[(int)facing];

    /// <summary>The facing of the 8-direction closest to the line <paramref name="from"/> → <paramref name="to"/> (distinct cells).</summary>
    public static Facing Toward(GridPos from, GridPos to) => (Facing)Array.IndexOf(Steps, GridDirection.Snap(from, to));
}
