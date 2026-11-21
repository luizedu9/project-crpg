namespace Crpg.Game.Data;

/// <summary>Which energy cost a <see cref="SpellResource"/> uses (MAGIC_SPEC §4); the Action is always paid too.</summary>
public enum SpellCostType
{
    /// <summary><c>ManaCost(mana)</c>.</summary>
    Mana,

    /// <summary><c>ResourceCost(kind, amount)</c>.</summary>
    Resource,

    /// <summary><c>ResourceOrManaCost(kind, amount, mana)</c>, resource first.</summary>
    ResourceOrMana,

    /// <summary><c>ResourceAndManaCost(kind, amount, mana)</c>.</summary>
    ResourceAndMana,
}
