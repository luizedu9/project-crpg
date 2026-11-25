using Crpg.Core.Battle.Events;
using Crpg.Core.Grid;
using Crpg.Game.Presentation.Units;
using Godot;

namespace Crpg.Game.Presentation.Events;

/// <summary>A patrol turned (PROJECT_SPEC §3.15.6): its sprite faces the new direction at once (the cone is redrawn after).</summary>
public sealed class UnitTurnedPresenter(UnitViewRegistry units) : IEventPresenter<UnitTurned>
{
    /// <inheritdoc />
    public Task PresentAsync(UnitTurned battleEvent)
    {
        var (dx, dy) = battleEvent.Facing.Step();
        units.Get(battleEvent.Unit).Visual.SetFacing(new Vector2(dx, dy));
        return Task.CompletedTask;
    }
}
