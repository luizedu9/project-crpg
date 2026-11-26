using Crpg.Core.Grid;

namespace Crpg.Core.Units;

/// <summary>
/// Walking with action tokens (Rulebook §4.3): steps are paid from the current Stride action's points; when the next
/// step costs more than what is left, a new Stride action starts — one token, a fresh <c>stride</c> points — and the
/// old points are lost. Pure: validation, execution, reachability and the AI share it.
/// </summary>
public static class StrideSteps
{
    /// <summary>
    /// Walks <paramref name="cells"/> (the unit's cell first) with <paramref name="resources"/>, each new Stride action
    /// giving <paramref name="stride"/> points (the bonus included). Stops before the first step it cannot pay.
    /// </summary>
    public static StrideWalk Walk(TurnResources resources, int stride, IReadOnlyList<GridPos> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        var points = resources.MovePoints;
        var spellPoints = resources.SpellMovePoints;
        var tokens = resources.Tokens;
        var parity = resources.DiagonalParity;
        var cost = 0;
        var ownSteps = 0;
        var strides = 0;
        var reached = 0;
        for (var i = 1; i < cells.Count; i++)
        {
            var diagonal = Octagonal.IsDiagonal(cells[i - 1], cells[i]);
            var step = diagonal ? Octagonal.DiagonalStepCost(parity) : Octagonal.OrthogonalStepCost;
            if (step > points)
            {
                if (tokens == 0 || step > stride)
                {
                    break;
                }

                tokens--;
                strides++;
                points = stride;
                spellPoints = resources.StrideBonus;
            }

            var own = points - spellPoints;
            ownSteps += step <= own ? 1 : 0;
            spellPoints -= Math.Max(0, step - own);
            points -= step;
            cost += step;
            parity = diagonal ? 1 - parity : parity;
            reached = i;
        }

        var after = resources with
        {
            MovePoints = points,
            SpellMovePoints = spellPoints,
            Tokens = tokens,
            DiagonalParity = parity,
        };
        return new StrideWalk(reached, cost, strides, ownSteps, after);
    }

    /// <summary>Whether the whole of <paramref name="cells"/> can be walked now.</summary>
    public static bool Fits(TurnResources resources, int stride, IReadOnlyList<GridPos> cells) =>
        Walk(resources, stride, cells).Reached == cells.Count - 1;

    /// <summary>The most movement points the unit could still spend this turn (an upper bound for path searches).</summary>
    public static int Budget(TurnResources resources, int stride) => resources.MovePoints + resources.Tokens * stride;
}
