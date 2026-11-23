using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Floats "Opportunity attack!" over the reacting unit; its attack plays on the following <see cref="AbilityUsed"/>.</summary>
public sealed class OpportunityAttackMadePresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<OpportunityAttackMade>
{
    /// <inheritdoc />
    public Task PresentAsync(OpportunityAttackMade battleEvent)
    {
        feedback.ShowCondition(units.Get(battleEvent.Attacker).GlobalPosition, "Opportunity attack!");
        return Task.CompletedTask;
    }
}
