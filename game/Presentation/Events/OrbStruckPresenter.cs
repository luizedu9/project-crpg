using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Ball Lightning (Rulebook §14): a bolt from the orb's cell to the enemy it strikes (its roll follows).</summary>
public sealed class OrbStruckPresenter(UnitViewRegistry units, GridLayout layout, FeedbackLayer feedback)
    : IEventPresenter<OrbStruck>
{
    /// <inheritdoc />
    public async Task PresentAsync(OrbStruck battleEvent) =>
        await feedback.PlayEffectAsync(
            LightningJumpedPresenter.VisualId, layout.CellCenter(battleEvent.Orb), units.Get(battleEvent.Target).GlobalPosition);
}
