using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Feedback;

namespace Crpg.Game.Presentation.Events;

/// <summary>Shows steam rising (floats "Steam!" on the first new cell) or clearing on the board (MAGIC_SPEC §7.29).</summary>
public sealed class SteamChangedPresenter(WaterLayer water, GridLayout layout, FeedbackLayer feedback)
    : IEventPresenter<SteamChanged>
{
    /// <inheritdoc />
    public Task PresentAsync(SteamChanged battleEvent)
    {
        water.ChangeSteam(battleEvent.Added, battleEvent.Removed);
        if (battleEvent.Added.Count > 0)
        {
            feedback.ShowInfo(layout.CellCenter(battleEvent.Added[0]), "Steam!");
        }

        return Task.CompletedTask;
    }
}
