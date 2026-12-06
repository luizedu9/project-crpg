using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Flies Ricochet's shot from the unit it hit to the enemy it bounces to (its own roll follows; Rulebook §10).</summary>
public sealed class ShotRicochetedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<ShotRicocheted>
{
    /// <summary>The VFX library id of the bounce.</summary>
    public const string VisualId = "ricochet";

    /// <inheritdoc />
    public async Task PresentAsync(ShotRicocheted battleEvent) =>
        await feedback.PlayEffectAsync(
            VisualId, units.Get(battleEvent.From).GlobalPosition, units.Get(battleEvent.To).GlobalPosition);
}
