using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Slides a pushed unit along its path (no walk cycle, no facing change) and floats "Pushed N".</summary>
public sealed class UnitPushedPresenter(UnitViewRegistry units, GridLayout layout, FeedbackLayer feedback)
    : IEventPresenter<UnitPushed>
{
    /// <inheritdoc />
    public async Task PresentAsync(UnitPushed battleEvent)
    {
        var view = units.Get(battleEvent.Unit);
        if (battleEvent.CellsMoved > 0)
        {
            await view.Visual.PlaySlideAsync(layout.PathToWorld(battleEvent.Path));
            feedback.ShowInfo(view.GlobalPosition, $"Pushed {battleEvent.CellsMoved}");
        }

        if (battleEvent.StoppedEarly)
        {
            await view.Visual.PlayHitAsync(critical: false);
        }
    }
}
