using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Shows the target reacting: hit (critical or not) or miss.</summary>
public sealed class AttackRolledPresenter(UnitViewRegistry units) : IEventPresenter<AttackRolled>
{
    /// <inheritdoc />
    public Task PresentAsync(AttackRolled battleEvent)
    {
        var target = units.Get(battleEvent.Target).Visual;
        return battleEvent.Hit ? target.PlayHitAsync(battleEvent.Critical) : target.PlayMissAsync();
    }
}
