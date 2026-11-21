using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Puts the newly equipped weapon's sprite in the unit's hand.</summary>
public sealed class WeaponEquippedPresenter(UnitViewRegistry units, WeaponSprites sprites) : IEventPresenter<WeaponEquipped>
{
    /// <inheritdoc />
    public Task PresentAsync(WeaponEquipped battleEvent)
    {
        units.Get(battleEvent.Unit).Visual.SetWeapon(sprites.For(battleEvent.WeaponId));
        return Task.CompletedTask;
    }
}
