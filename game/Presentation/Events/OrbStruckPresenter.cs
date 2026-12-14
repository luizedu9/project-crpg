using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Ball Lightning (Rulebook §14): bolts from the orb's cell to every enemy it strikes, all at once (rolls follow).</summary>
public sealed class OrbStruckPresenter(UnitViewRegistry units, GridLayout layout, FeedbackLayer feedback)
    : IEventPresenter<OrbStruck>
{
    /// <inheritdoc />
    public async Task PresentAsync(OrbStruck battleEvent) =>
        await Task.WhenAll(battleEvent.Targets.Select(target => feedback.PlayEffectAsync(
            LightningJumpedPresenter.VisualId, layout.CellCenter(battleEvent.Orb), units.Get(target).GlobalPosition)));
}
