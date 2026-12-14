using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Draws a lightning bolt from the unit the chain left to the enemy it jumps to (the cast's d20 is judged against it next).</summary>
public sealed class LightningJumpedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<LightningJumped>
{
    /// <summary>The VFX library id of a chain jump.</summary>
    public const string VisualId = "lightning";

    /// <inheritdoc />
    public async Task PresentAsync(LightningJumped battleEvent) =>
        await feedback.PlayEffectAsync(
            VisualId, units.Get(battleEvent.From).GlobalPosition, units.Get(battleEvent.To).GlobalPosition);
}
