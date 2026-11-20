using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Plays the user's ability animation toward the target cell.</summary>
public sealed class AbilityUsedPresenter(UnitViewRegistry units, GridLayout layout) : IEventPresenter<AbilityUsed>
{
    /// <inheritdoc />
    public Task PresentAsync(AbilityUsed battleEvent)
    {
        var user = units.Get(battleEvent.User);
        var target = layout.CellCenter(battleEvent.Target);
        user.Visual.SetFacing(target - user.GlobalPosition);
        return user.Visual.PlayAbilityAsync(battleEvent.VisualId, target);
    }
}
