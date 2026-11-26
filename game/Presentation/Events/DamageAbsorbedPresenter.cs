using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Floats "Absorbed N" over the unit (Rulebook §10); the reduced damage and the kinetic gain follow.</summary>
public sealed class DamageAbsorbedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<DamageAbsorbed>
{
    /// <inheritdoc />
    public Task PresentAsync(DamageAbsorbed battleEvent)
    {
        feedback.ShowCondition(units.Get(battleEvent.Unit).GlobalPosition, $"Absorbed {battleEvent.Prevented}");
        return Task.CompletedTask;
    }
}
