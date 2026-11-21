using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Plays the user's ability animation toward the target, then the ability's effect (projectile / impact).</summary>
public sealed class AbilityUsedPresenter(UnitViewRegistry units, GridLayout layout, FeedbackLayer feedback)
    : IEventPresenter<AbilityUsed>
{
    /// <inheritdoc />
    public async Task PresentAsync(AbilityUsed battleEvent)
    {
        var user = units.Get(battleEvent.User);
        var target = layout.CellCenter(battleEvent.Target);
        user.Visual.SetFacing(target - user.GlobalPosition);
        await user.Visual.PlayAbilityAsync(battleEvent.VisualId, target);
        await feedback.PlayEffectAsync(battleEvent.VisualId, user.GlobalPosition, target);
    }
}
