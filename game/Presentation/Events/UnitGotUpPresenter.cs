using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// A Downed or Unconscious hero gets up (Rulebook §3.3): on its cell, its health bar set, standing.
/// </summary>
public sealed class UnitGotUpPresenter(UnitViewRegistry units, GridLayout layout, FeedbackLayer feedback)
    : IEventPresenter<UnitGotUp>
{
    /// <inheritdoc />
    public Task PresentAsync(UnitGotUp battleEvent)
    {
        var view = units.Get(battleEvent.Unit);
        view.GlobalPosition = layout.CellCenter(battleEvent.Cell);
        view.Visible = true;
        view.SetHealth(battleEvent.Hp);
        feedback.ShowInfo(view.GlobalPosition, "Back up");
        return view.Visual.PlayGetUpAsync();
    }
}
