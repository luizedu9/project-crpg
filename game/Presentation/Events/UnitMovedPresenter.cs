using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Walks the unit along the event's path, cell by cell.</summary>
public sealed class UnitMovedPresenter(UnitViewRegistry units, GridLayout layout) : IEventPresenter<UnitMoved>
{
    /// <inheritdoc />
    public Task PresentAsync(UnitMoved battleEvent)
    {
        var path = layout.PathToWorld(battleEvent.Path);
        var visual = units.Get(battleEvent.Unit).Visual;
        visual.SetFacing(path[^1] - path[0]);
        return visual.PlayMoveAsync(path);
    }
}
