using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>A teleport (god mode, PROJECT_SPEC §4.12): a bolt from where the unit stood to where it lands, then the unit snaps there.</summary>
public sealed class UnitTeleportedPresenter(UnitViewRegistry units, GridLayout layout, FeedbackLayer feedback)
    : IEventPresenter<UnitTeleported>
{
    /// <inheritdoc />
    public async Task PresentAsync(UnitTeleported battleEvent)
    {
        var view = units.Get(battleEvent.Unit);
        var (from, to) = (layout.CellCenter(battleEvent.From), layout.CellCenter(battleEvent.To));
        await feedback.PlayEffectAsync(LightningJumpedPresenter.VisualId, from, to);
        await view.Visual.PlaySlideAsync([from, to]); // one quick step: the bolt carried it
    }
}
