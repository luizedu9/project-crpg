using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// Walks the whole party at once (EXPLORATION_SPEC §1.2): every unit plays its lockstep path together, so a repeated cell
/// is a step spent waiting; cells after a unit's last step are dropped.
/// </summary>
public sealed class PartyMovedPresenter(UnitViewRegistry units, GridLayout layout) : IEventPresenter<PartyMoved>
{
    /// <inheritdoc />
    public Task PresentAsync(PartyMoved battleEvent)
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
