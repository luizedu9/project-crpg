using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Feedback;

namespace Crpg.Game.Presentation.Events;

/// <summary>Shows steam, a Toxic Cloud or darkness filling (floats its name on the first new cell) or clearing (Rulebook §4.9).</summary>
public sealed class AreaEffectChangedPresenter(GroundLayer ground, GridLayout layout, FeedbackLayer feedback)
    : IEventPresenter<AreaEffectChanged>
{
    /// <inheritdoc />
    public Task PresentAsync(AreaEffectChanged battleEvent)
    {
        ground.ChangeEffect(battleEvent.Effect, battleEvent.Added, battleEvent.Removed);
        if (battleEvent.Added.Count > 0)
        {
            feedback.ShowInfo(layout.CellCenter(battleEvent.Added[0]), $"{UI.TooltipText.ForAreaEffect(battleEvent.Effect)}!");
        }

        return Task.CompletedTask;
    }
}
