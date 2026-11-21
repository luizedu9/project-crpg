using Crpg.Core.Abilities;
using Crpg.Core.Grid;

namespace Crpg.Core.Units;

/// <summary>Runtime state of one unit in a battle. Read-only outside Core; only <c>BattleEngine</c> mutates it.</summary>
public sealed class Unit
{
    private readonly List<WeaponDefinition> _inventory;

    internal Unit(UnitId id, UnitDefinition definition, Faction faction, GridPos position)
    {
        Id = id;
        Definition = definition;
        Faction = faction;
        Position = position;
        Hp = definition.MaxHp;
        _inventory = definition.Weapons.ToList();
        EquippedWeapon = definition.StartingWeapon;
    }

    /// <summary>Battle identity.</summary>
    public UnitId Id { get; }

    /// <summary>Content this unit was created from.</summary>
    public UnitDefinition Definition { get; }

    /// <summary>Side the unit fights for.</summary>
    public Faction Faction { get; }

    /// <summary>Current cell (the single source of truth for the unit's location).</summary>
    public GridPos Position { get; internal set; }

    /// <summary>Current hit points, never below 0.</summary>
    public int Hp { get; internal set; }

    /// <summary>Resources for the current turn; <see cref="TurnResources.None"/> outside its turn.</summary>
    public TurnResources Resources { get; internal set; }

    /// <summary>Weapons currently carried (the equipped one included).</summary>
    public IReadOnlyList<WeaponDefinition> Inventory => _inventory;

    /// <summary>The weapon in hand; null when unarmed.</summary>
    public WeaponDefinition? EquippedWeapon { get; internal set; }

    /// <summary>False once HP reaches 0 (§3.8).</summary>
    public bool IsAlive => Hp > 0;

    /// <summary>Armor class from the definition.</summary>
    public int ArmorClass => Definition.ArmorClass;

    /// <summary>Abilities usable now: the equipped weapon's, then innate ones.</summary>
    public IReadOnlyList<AbilityDefinition> Abilities =>
        (EquippedWeapon?.Abilities ?? []).Concat(Definition.InnateAbilities).ToList();

    /// <summary>The usable ability with <paramref name="id"/>, or null.</summary>
    public AbilityDefinition? FindAbility(AbilityId id) => Abilities.FirstOrDefault(a => a.Id == id);

    /// <summary>The carried weapon with <paramref name="weaponId"/>, or null.</summary>
    public WeaponDefinition? FindWeapon(string weaponId) => _inventory.FirstOrDefault(w => w.Id == weaponId);

    /// <summary>Removes a carried weapon; unequips it if it was in hand.</summary>
    internal void RemoveWeapon(WeaponDefinition weapon)
    {
        _inventory.Remove(weapon);
        if (EquippedWeapon == weapon)
        {
            EquippedWeapon = null;
        }
    }
}
