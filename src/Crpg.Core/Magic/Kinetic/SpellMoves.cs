using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Where Kinetic spells move units (Rulebook §10) — Swing, Launch, Juggernaut's charge and the units it shoves aside,
/// Ricochet's bounce — and the destinations a caster picks for a spell that carries its target (Swing,
/// Launch). Validator, execution, previews, the UI and the AI share it.
/// </summary>
public static class SpellMoves
{
    /// <summary>The 8 cells around a cell, clockwise on screen from the one above it.</summary>
    private static readonly (int Dx, int Dy)[] Ring =
        [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)];

    /// <summary>
    /// Whether the spell's second click is a destination: for its target (Swing, Launch) or for the caster
    /// beside it (Arc Step, Rulebook §14).
    /// </summary>
    public static bool PicksDestination(SpellDefinition spell)
    {
        ArgumentNullException.ThrowIfNull(spell);
        return spell.Effects.Any(e => e is SwingEffect or LaunchEffect or ArcStepEffect);
    }

    /// <summary>
    /// Every destination <paramref name="caster"/>'s <paramref name="spell"/> could carry <paramref name="moved"/> to now,
    /// row then column; empty for a spell that picks none.
    /// </summary>
    public static IReadOnlyList<GridPos> Destinations(
        IReadOnlyBattleState state, Unit caster, SpellDefinition spell, Unit moved)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(spell);
        ArgumentNullException.ThrowIfNull(moved);
        IEnumerable<GridPos> cells = spell.Effects
            .FirstOrDefault(e => e is SwingEffect or LaunchEffect or ArcStepEffect)
            switch
            {
                SwingEffect => SwingCells(state, caster, moved),
                LaunchEffect launch => LaunchCells(state, moved, launch.Cells),
                ArcStepEffect => ArcStepCells(state, moved),
                _ => [],
            };
        return cells.OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
    }

    /// <summary>
    /// The cells <paramref name="moved"/> would pass from its cell to <paramref name="to"/> (both included) — Launch's
    /// straight line, Swing's arc around the caster — or null when <paramref name="to"/> isn't one of its
    /// <see cref="Destinations"/>.
    /// </summary>
    public static IReadOnlyList<GridPos>? Path(
        IReadOnlyBattleState state, Unit caster, SpellDefinition spell, Unit moved, GridPos to)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(spell);
        ArgumentNullException.ThrowIfNull(moved);
        return spell.Effects.FirstOrDefault(e => e is SwingEffect or LaunchEffect or ArcStepEffect)
            switch
        {
            ArcStepEffect when ArcStepCells(state, moved).Contains(to) => [caster.Position, to], // the caster teleports
            SwingEffect when SwingCells(state, caster, moved).Contains(to) => SwingArc(caster.Position, moved.Position, to),
            LaunchEffect launch when LaunchCells(state, moved, launch.Cells).Contains(to) => Straight(moved.Position, to),
            _ => null,
        };
    }

    /// <summary>Arc Step's landings (Rulebook §14): every free cell adjacent to the Charged <paramref name="unit"/>.</summary>
    public static IReadOnlyList<GridPos> ArcStepCells(IReadOnlyBattleState state, Unit unit)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        return Ring.Select(d => unit.Position.Offset(d.Dx, d.Dy)).Where(c => IsFree(state, c)).ToList();
    }

    /// <summary>
    /// Swing's destinations (Rulebook §10): every free cell adjacent to <paramref name="caster"/> — inside the map,
    /// walkable, with no unit or object — other than <paramref name="moved"/>'s own.
    /// </summary>
    public static IReadOnlyList<GridPos> SwingCells(IReadOnlyBattleState state, Unit caster, Unit moved)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(moved);
        return Ring.Select(d => caster.Position.Offset(d.Dx, d.Dy))
            .Where(c => c != moved.Position && IsFree(state, c))
            .ToList();
    }

    /// <summary>
    /// Where a Swing of <paramref name="moved"/> toward <paramref name="chosen"/> lands (Rulebook §10): the chosen cell, if
    /// still free; when <paramref name="reduced"/> (a Graze, or a Heavy target) only a cell also adjacent to where it stood —
    /// the chosen one if it is, else the free one nearest to it (ties: clockwise from above the caster). Null when none.
    /// </summary>
    public static GridPos? SwingLanding(
        IReadOnlyBattleState state, Unit caster, Unit moved, GridPos chosen, bool reduced)
    {
        var cells = SwingCells(state, caster, moved)
            .Where(c => !reduced || Octagonal.Distance(c, moved.Position) == 1)
            .ToList();
        return cells.Contains(chosen) ? chosen
            : !reduced || cells.Count == 0 ? null
            : cells.OrderBy(c => Octagonal.Distance(c, chosen)).First();
    }

    /// <summary>
    /// The cells around <paramref name="center"/> from <paramref name="from"/> to <paramref name="to"/>, both included, the
    /// short way round (clockwise on a tie): the arc a Swing draws. A straight pair when either isn't adjacent to the center.
    /// </summary>
    public static IReadOnlyList<GridPos> SwingArc(GridPos center, GridPos from, GridPos to)
    {
        var start = Array.IndexOf(Ring, (from.X - center.X, from.Y - center.Y));
        var end = Array.IndexOf(Ring, (to.X - center.X, to.Y - center.Y));
        if (start < 0 || end < 0)
        {
            return [from, to];
        }

        var clockwise = (end - start + Ring.Length) % Ring.Length;
        var step = clockwise <= Ring.Length / 2 ? 1 : -1;
        var arc = new List<GridPos>();
        for (var i = start; ; i = (i + step + Ring.Length) % Ring.Length)
        {
            arc.Add(center.Offset(Ring[i].Dx, Ring[i].Dy));
            if (i == end)
            {
                return arc;
            }
        }
    }

    /// <summary>Launch's destinations (Rulebook §10): the landing in each of the 8 directions that moves it at all.</summary>
    public static IReadOnlyList<GridPos> LaunchCells(IReadOnlyBattleState state, Unit moved, int maxCells)
    {
        ArgumentNullException.ThrowIfNull(moved);
        return Ring.Select(d => LaunchLanding(state, moved, d.Dx, d.Dy, maxCells))
            .Where(c => c != moved.Position)
            .ToList();
    }

    /// <summary>
    /// Where a unit thrown along (dx, dy) lands (Launch, Rulebook §10): the farthest cell, at most
    /// <paramref name="maxCells"/> away, before a wall, a blocked corner, the map edge, an object or a unit; its own cell
    /// when the first step is blocked. Ground states don't stop it.
    /// </summary>
    public static GridPos LaunchLanding(IReadOnlyBattleState state, Unit moved, int dx, int dy, int maxCells)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(moved);
        var current = moved.Position;
        for (var i = 0; i < maxCells; i++)
        {
            var next = current.Offset(dx, dy);
            if (!state.Map.Contains(next) || !GridDirection.CanStep(state.Map, current, dx, dy)
                || state.UnitAt(next) is { } other && other.Id != moved.Id)
            {
                break;
            }

            current = next;
        }

        return current;
    }

    /// <summary>
    /// Juggernaut's charge (Rulebook §10) from <paramref name="caster"/>'s cell to <paramref name="to"/>, both included:
    /// <paramref name="to"/> lies 1 to <paramref name="maxCells"/> steps away in one of the 8 directions, every step is
    /// walkable (no wall, blocked corner or map edge), every cell on the way holds no unit or only an enemy (not an ally or
    /// an object), and <paramref name="to"/> is free. Null otherwise.
    /// </summary>
    public static IReadOnlyList<GridPos>? ChargePath(IReadOnlyBattleState state, Unit caster, GridPos to, int maxCells)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        if (Direction(caster.Position, to) is not { } direction || direction.Steps > maxCells)
        {
            return null;
        }

        var (dx, dy, steps) = direction;
        var path = new List<GridPos> { caster.Position };
        var current = caster.Position;
        for (var i = 1; i <= steps; i++)
        {
            var next = current.Offset(dx, dy);
            if (!state.Map.Contains(next) || !GridDirection.CanStep(state.Map, current, dx, dy))
            {
                return null;
            }

            var there = state.UnitAt(next);
            if (there is not null && there.Id != caster.Id
                && (i == steps || there.IsObject || there.Faction == caster.Faction))
            {
                return null; // the last cell must be free; on the way only enemies are passed through
            }

            path.Add(next);
            current = next;
        }

        return path;
    }

    /// <summary>
    /// The enemies a charge along <paramref name="path"/> (<see cref="ChargePath"/>) passes through, in order: the units on
    /// its cells between the first and the last.
    /// </summary>
    public static IReadOnlyList<Unit> Passed(IReadOnlyBattleState state, Unit caster, IReadOnlyList<GridPos> path)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(path);
        return path.Skip(1).Take(path.Count - 2)
            .Select(state.UnitAt)
            .OfType<Unit>()
            .Where(u => u.Id != caster.Id && u.Faction != caster.Faction && !u.IsObject)
            .ToList();
    }

    /// <summary>
    /// Where a unit passed by a charge along <paramref name="charge"/> is shoved aside (Juggernaut, Rulebook §10):
    /// perpendicular to the charge, to its right if that cell is free, else to its left if that one is, else to its right
    /// (it collides there).
    /// </summary>
    public static (int Dx, int Dy) Aside(IReadOnlyBattleState state, Unit unit, (int Dx, int Dy) charge)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        (int Dx, int Dy) right = (-charge.Dy, charge.Dx);
        (int Dx, int Dy) left = (charge.Dy, -charge.Dx);
        bool Free((int Dx, int Dy) d) =>
            GridDirection.CanStep(state.Map, unit.Position, d.Dx, d.Dy) && IsFree(state, unit.Position.Offset(d.Dx, d.Dy));
        return Free(right) || !Free(left) ? right : left;
    }

    /// <summary>
    /// Where Ricochet's shot bounces from <paramref name="first"/> (Rulebook §10): another living enemy of
    /// <paramref name="caster"/> within <paramref name="range"/> of it that it can see (steam blocks the line) — the nearest
    /// to it, then the nearest to the caster, then the first placed. Null when there is none.
    /// </summary>
    public static Unit? BounceTarget(IReadOnlyBattleState state, Unit caster, Unit first, int range)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(first);
        var sight = state.MapFor(Delivery.Ranged);
        return state.Units
            .Select((unit, order) => (unit, order))
            .Where(c => c.unit.IsAlive && !c.unit.IsObject && c.unit.Id != first.Id && c.unit.Faction != caster.Faction
                && Octagonal.Distance(first.Position, c.unit.Position) <= range
                && LineOfSight.HasLineOfSight(sight, first.Position, c.unit.Position))
            .OrderBy(c => Octagonal.Distance(first.Position, c.unit.Position))
            .ThenBy(c => Octagonal.Distance(caster.Position, c.unit.Position))
            .ThenBy(c => c.order)
            .Select(c => c.unit)
            .FirstOrDefault();
    }

    /// <summary>Whether a unit could be put on <paramref name="cell"/>: inside the map, walkable, with no unit or object.</summary>
    private static bool IsFree(IReadOnlyBattleState state, GridPos cell) =>
        state.Map.Contains(cell) && state.Map.IsWalkable(cell) && state.UnitAt(cell) is null;

    /// <summary>The cells from <paramref name="from"/> to <paramref name="to"/> on a straight line, both included.</summary>
    private static List<GridPos> Straight(GridPos from, GridPos to)
    {
        var (dx, dy, steps) = Direction(from, to) ?? (0, 0, 0);
        return Enumerable.Range(0, steps + 1).Select(i => from.Offset(dx * i, dy * i)).ToList();
    }

    /// <summary>The unit step and step count from <paramref name="from"/> to <paramref name="to"/> on one of the 8 lines; null otherwise.</summary>
    private static (int Dx, int Dy, int Steps)? Direction(GridPos from, GridPos to)
    {
        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        var steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
        return steps == 0 || (dx != 0 && dy != 0 && Math.Abs(dx) != Math.Abs(dy))
            ? null
            : (Math.Sign(dx), Math.Sign(dy), steps);
    }
}
