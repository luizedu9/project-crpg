using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Updates the target's health bar from the event (floating numbers arrive in M5).</summary>
public sealed class DamageDealtPresenter(UnitViewRegistry units) : IEventPresenter<DamageDealt>
{
    /// <inheritdoc />
    public Task PresentAsync(DamageDealt battleEvent)
    {
        units.Get(battleEvent.Target).SetHealth(battleEvent.HpAfter);
        return Task.CompletedTask;
    }
}
