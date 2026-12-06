using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Floats "Haste +2 ◆" over the unit that regained action tokens (Rulebook §10).</summary>
public sealed class TokensRestoredPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<TokensRestored>
{
    /// <inheritdoc />
    public Task PresentAsync(TokensRestored battleEvent)
    {
        feedback.ShowCondition(units.Get(battleEvent.Unit).GlobalPosition, $"Haste +{battleEvent.Tokens} ◆");
        return Task.CompletedTask;
    }
}
