using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Empties the unit's hand when its weapon leaves the inventory (e.g. the lance is thrown).</summary>
public sealed class WeaponLostPresenter(UnitViewRegistry units) : IEventPresenter<WeaponLost>
{
    /// <inheritdoc />
    public Task PresentAsync(WeaponLost battleEvent)
    {
        units.Get(battleEvent.Unit).Visual.SetWeapon(null);
        return Task.CompletedTask;
    }
}
