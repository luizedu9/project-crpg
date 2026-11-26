namespace Crpg.Core.Grid;

/// <summary>Octagonal distance and step-cost rules (Rulebook §4.2). The only distance metric in gameplay.</summary>
public static class Octagonal
{
    /// <summary>Cost of an orthogonal step.</summary>
    public const int OrthogonalStepCost = 1;

    /// <summary>Cost of the 1st, 3rd, 5th… diagonal step.</summary>
    public const int CheapDiagonalStepCost = 1;

    /// <summary>Cost of the 2nd, 4th, 6th… diagonal step.</summary>
    public const int ExpensiveDiagonalStepCost = 2;

    /// <summary>Obstacle-free octagonal distance: <c>max(dx, dy) + floor(min(dx, dy) / 2)</c>.</summary>
    public static int Distance(GridPos a, GridPos b)
    {
        var dx = Math.Abs(a.X - b.X);
        var dy = Math.Abs(a.Y - b.Y);
        return Math.Max(dx, dy) + (Math.Min(dx, dy) / 2);
    }

    /// <summary>Cost of the next diagonal step: cheap when <paramref name="diagonalsSoFar"/> is even, expensive when odd.</summary>
    public static int DiagonalStepCost(int diagonalsSoFar)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(diagonalsSoFar);
        return diagonalsSoFar % 2 == 0 ? CheapDiagonalStepCost : ExpensiveDiagonalStepCost;
    }

    /// <summary>True when the step from <paramref name="from"/> to <paramref name="to"/> changes both X and Y.</summary>
    public static bool IsDiagonal(GridPos from, GridPos to) => from.X != to.X && from.Y != to.Y;
}
