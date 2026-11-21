using Godot;

namespace Crpg.Game.Data;

/// <summary>Unit content (spec §3.2) edited as <c>content/units/*.tres</c>, including which visual scene shows it (spec §7.4).</summary>
[GlobalClass]
public partial class UnitResource : Resource
{
    /// <summary>Content id (e.g. <c>goblin</c>); also the prefix of generated unit ids.</summary>
    [Export] public string Id { get; set; } = "";

    /// <summary>UI name.</summary>
    [Export] public string Name { get; set; } = "";

    /// <summary>Hit points.</summary>
    [Export] public int MaxHp { get; set; } = 10;

    /// <summary>Armor class.</summary>
    [Export] public int ArmorClass { get; set; } = 10;

    /// <summary>Movement points per turn.</summary>
    [Export] public int Speed { get; set; } = 6;

    /// <summary>Added to the initiative d20.</summary>
    [Export] public int InitiativeBonus { get; set; }

    /// <summary>Carried weapons (the inventory).</summary>
    [Export] public Godot.Collections.Array<WeaponResource> Weapons { get; set; } = [];

    /// <summary>Weapon in hand at battle start (must be one of <see cref="Weapons"/>); null = the first weapon.</summary>
    [Export] public WeaponResource? StartingWeapon { get; set; }

    /// <summary>Abilities not tied to a weapon (e.g. a wolf's bite).</summary>
    [Export] public Godot.Collections.Array<AbilityResource> InnateAbilities { get; set; } = [];

    /// <summary>Known spells (MAGIC_SPEC §5), usable with any weapon.</summary>
    [Export] public Godot.Collections.Array<SpellResource> Spells { get; set; } = [];

    /// <summary>How hard the unit is to move (kinetic spells); positive.</summary>
    [Export] public int Mass { get; set; } = 2;

    /// <summary>The character's mana capacity (starts full; MAGIC_SPEC §3.2); 0 = no mana (enemies for now).</summary>
    [Export] public int MaxMana { get; set; }

    /// <summary>Visual scene (root implements <c>IUnitVisual</c>); null uses the unit view's default shape visual.</summary>
    [Export] public PackedScene? VisualScene { get; set; }
}
