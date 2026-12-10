using Crpg.Core.Abilities;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The icon of one of a unit's abilities, shared by the action bar and the unit sheet: the unarmed Strike (Rulebook
/// §8.1) shows the fist; a weapon ability its own icon (by weapon + ability id), else the weapon's sprite; any other
/// ability its icon by ability id (null when it has none).
/// </summary>
public static class AbilityIcon
{
    /// <summary>
    /// <paramref name="abilityIcons"/>: icons by ability id and by weapon key (<c>ContentMapper.WeaponAbilityKey</c>);
    /// <paramref name="itemSprite"/>: an item's sprite by id.
    /// </summary>
    public static Texture2D? For(
        Unit unit,
        AbilityDefinition ability,
        AbilityId unarmedId,
        Texture2D? unarmedIcon,
        IReadOnlyDictionary<string, Texture2D?> abilityIcons,
        Func<string?, Texture2D?> itemSprite)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(ability);
        ArgumentNullException.ThrowIfNull(abilityIcons);
        ArgumentNullException.ThrowIfNull(itemSprite);
        if (ability.Id == unarmedId)
        {
            return unarmedIcon;
        }

        if (ability.Source != AbilitySource.Weapon)
        {
            return abilityIcons.GetValueOrDefault(ability.Id.Value);
        }

        var weaponId = unit.EquippedWeapon?.Id;
        return weaponId is null
            ? null
            : abilityIcons.GetValueOrDefault(Crpg.Game.Data.ContentMapper.WeaponAbilityKey(weaponId, ability.Id.Value))
              ?? itemSprite(weaponId);
    }
}
