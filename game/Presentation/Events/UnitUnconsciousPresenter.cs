using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// A Downed hero bleeds out (Rulebook §3.3): floats "Unconscious"; the figure keeps lying on its cell (it already lies
/// down from going Downed).
/// </summary>
public sealed class UnitUnconsciousPresenter(UnitViewRegistry units, FeedbackLayer feedback) : IEventPresenter<UnitUnconscious>
{
    /// <inheritdoc />
    public Task PresentAsync(UnitUnconscious battleEvent)
    {
        var view = units.Get(battleEvent.Unit);
        feedback.ShowCondition(view.GlobalPosition, "Unconscious");
        return Task.CompletedTask;
    }
}
