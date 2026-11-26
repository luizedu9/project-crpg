using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Floats the reaction spell's name ("Deflect!") over the unit that reacted (Rulebook §6.1).</summary>
public sealed class ReactionUsedPresenter(UnitViewRegistry units, FeedbackLayer feedback, IReadOnlyBattleState state)
    : IEventPresenter<ReactionUsed>
{
    /// <inheritdoc />
    public Task PresentAsync(ReactionUsed battleEvent)
    {
        var reactor = state.GetUnit(battleEvent.Reactor);
        var name = reactor.Definition.KnownSpells.FirstOrDefault(s => s.Id == battleEvent.Ability)?.Name ?? "Reaction";
        feedback.ShowCondition(units.Get(battleEvent.Reactor).GlobalPosition, $"{name}!");
        return Task.CompletedTask;
    }
}
