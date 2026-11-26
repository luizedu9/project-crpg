using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// Walks every unit of a world tick at once (PROJECT_SPEC §4.7, Rulebook §18: the party and the patrols): all paths play
/// together; a repeated cell is a step spent waiting, cells after a unit's last step are dropped.
/// </summary>
public sealed class UnitsWalkedPresenter(UnitViewRegistry units, GridLayout layout) : IEventPresenter<UnitsWalked>
{
    /// <inheritdoc />
    public Task PresentAsync(UnitsWalked battleEvent)
    {
        var walks = new List<Task>();
        foreach (var path in battleEvent.Paths)
        {
            var cells = path.Cells;
            var last = cells.Count - 1;
            while (last > 0 && cells[last] == cells[last - 1])
            {
                last--;
            }

            if (last > 0)
            {
                walks.Add(units.Get(path.Unit).Visual.PlayMoveAsync(layout.PathToWorld(cells.Take(last + 1).ToList())));
            }
        }

        return Task.WhenAll(walks);
    }
}
