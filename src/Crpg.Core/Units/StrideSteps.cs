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
    /// giving <paramref name="stride"/> points (the bonus included). Stops before the first step it cannot pay. With
    /// <paramref name="kineticDistance"/>, counts the Stride actions that earn kinetic (Rulebook §9.4): once each, when it
    /// ends — here, when a new one starts or the walk stops — at least that far from where it began, measured to the last
    /// cell reached with the unit's own points (Surge's extra points give none).
    /// </summary>
    /// <remarks>
    /// With <paramref name="map"/>, ground states count (Rulebook §4.9) unless <paramref name="ignoreGround"/>: entering
    /// oil ends the Stride action (its points
    /// are lost) and the walk stops there. With <paramref name="slow"/> every step costs double (Slow, Rulebook §7).
    /// </remarks>
    public static StrideWalk Walk(
        TurnResources resources,
        int stride,
        IReadOnlyList<GridPos> cells,
        int? kineticDistance = null,
        GridMap? map = null,
        bool ignoreGround = false,
        int heavyMultiplier = 2,
        bool slow = false)
    {
        ArgumentNullException.ThrowIfNull(cells);
        var points = resources.MovePoints;
        var spellPoints = resources.SpellMovePoints;
        var tokens = resources.Tokens;
        var restored = resources.Restored;
        var hasted = resources.StrideRestored;
        var parity = resources.DiagonalParity;
        var cost = 0;
        var strides = 0;
        var reached = 0;
        var gains = 0;
        var striding = points > 0;
        var origin = resources.StrideOrigin;
        var gained = resources.StrideGained;
        var ownEnd = cells.Count > 0 ? cells[0] : origin;

        void EndOfStride()
        {
            if (striding && !gained && !hasted && kineticDistance is { } far && Octagonal.Distance(origin, ownEnd) >= far)
            {
                gains++;
                gained = true;
            }
        }

        for (var i = 1; i < cells.Count; i++)
        {
            var diagonal = Octagonal.IsDiagonal(cells[i - 1], cells[i]);
            var step = diagonal ? Octagonal.DiagonalStepCost(parity) : Octagonal.OrthogonalStepCost;
            step = map?.EnterCost(cells[i], step, heavyMultiplier, slow) ?? (slow ? step * heavyMultiplier : step);
            if (step > points)
            {
                if (tokens == 0 || step > stride)
                {
                    break;
                }

                EndOfStride();
                tokens--;
                hasted = restored > 0; // a restored token pays first; that Stride gives no kinetic (Haste, Rulebook §10)
                restored -= hasted ? 1 : 0;
                strides++;
                points = stride;
                spellPoints = resources.StrideBonus;
                striding = true;
                origin = cells[i - 1];
                ownEnd = origin;
                gained = false;
            }

            var own = points - spellPoints;
            if (step <= own)
            {
                ownEnd = cells[i];
            }

            spellPoints -= Math.Max(0, step - own);
            points -= step;
            cost += step;
            parity = diagonal ? 1 - parity : parity;
            reached = i;
            if (map is not null && !ignoreGround && map.IsSlippery(cells[i]))
            {
                EndOfStride(); // the Stride ends on the oil
                points = 0;
                spellPoints = 0;
                striding = false;
                break;
            }
        }

        EndOfStride();
        var after = resources with
        {
            StrideOrigin = origin,
            StrideGained = gained,
            MovePoints = points,
            SpellMovePoints = spellPoints,
            Tokens = tokens,
            Restored = restored,
            StrideRestored = hasted,
            DiagonalParity = parity,
        };
        return new StrideWalk(reached, cost, strides, gains, after);
    }

    /// <summary>Whether the whole of <paramref name="cells"/> can be walked now (ground states on <paramref name="map"/> included).</summary>
    public static bool Fits(
        TurnResources resources, int stride, IReadOnlyList<GridPos> cells, GridMap? map = null, bool ignoreGround = false,
        int heavyMultiplier = 2, bool slow = false) =>
        Walk(resources, stride, cells, null, map, ignoreGround, heavyMultiplier, slow).Reached == cells.Count - 1;

    /// <summary>
    /// <see cref="Walk"/> for <paramref name="unit"/> now: its resources, Stride per token and whether it ignores ground
    /// states, on <paramref name="map"/> (the battle's derived map). <paramref name="stride"/>: the points per Stride
    /// action when they differ from the unit's own (Slipstream's tailwind, <c>Magic.Tailwind.StrideOf</c>).
    /// </summary>
    public static StrideWalk For(
        Unit unit, GridMap map, IReadOnlyList<GridPos> cells, int heavyMultiplier = 2, int? kineticDistance = null,
        int? stride = null)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return Walk(
            unit.Resources, stride ?? unit.StridePerToken, cells, kineticDistance, map, unit.IgnoresGroundStates,
            heavyMultiplier, unit.IsSlow);
    }

    /// <summary>The most movement points the unit could still spend this turn (an upper bound for path searches).</summary>
    public static int Budget(TurnResources resources, int stride) => resources.MovePoints + resources.Tokens * stride;
}
