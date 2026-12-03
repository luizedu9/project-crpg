using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>A hero goes Downed (Rulebook §3.3): floats "Downed" and lays the figure down on its cell.</summary>
public sealed class UnitDownedPresenter(UnitViewRegistry units, FeedbackLayer feedback) : IEventPresenter<UnitDowned>
{
    /// <inheritdoc />
    public Task PresentAsync(UnitDowned battleEvent)
    {
        var view = units.Get(battleEvent.Unit);
        view.SetHealth(0);
        feedback.ShowCondition(view.GlobalPosition, $"Downed · Bleeding {battleEvent.Bleeding}");
        return view.Visual.PlayDownedAsync();
    }
}
