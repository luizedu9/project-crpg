using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Draws a lightning bolt from the unit the chain left to the unit it reached; floats "Conducts" over an ally.</summary>
public sealed class LightningJumpedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<LightningJumped>
{
    /// <summary>The VFX library id of a chain jump.</summary>
    public const string VisualId = "lightning";

    /// <inheritdoc />
    public async Task PresentAsync(LightningJumped battleEvent)
    {
        var to = units.Get(battleEvent.To);
        await feedback.PlayEffectAsync(VisualId, units.Get(battleEvent.From).GlobalPosition, to.GlobalPosition);
        if (battleEvent.Conducted)
        {
            feedback.ShowInfo(to.GlobalPosition, "Conducts");
        }
    }
}
