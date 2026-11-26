using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Shows the target reacting: hit (with "Critical!" text on a crit) or miss (with "Miss" text).</summary>
public sealed class AttackRolledPresenter(UnitViewRegistry units, FeedbackLayer feedback) : IEventPresenter<AttackRolled>
{
    /// <inheritdoc />
    public Task PresentAsync(AttackRolled battleEvent)
    {
        var target = units.Get(battleEvent.Target);
        if (battleEvent.Outcome == RollOutcome.Miss)
        {
            feedback.ShowMiss(target.GlobalPosition);
            return target.Visual.PlayMissAsync();
        }

        if (battleEvent.Critical)
        {
            feedback.ShowCritical(target.GlobalPosition);
        }
        else if (battleEvent.Graze)
        {
            feedback.ShowGraze(target.GlobalPosition);
        }

        return target.Visual.PlayHitAsync(battleEvent.Critical);
    }
}
