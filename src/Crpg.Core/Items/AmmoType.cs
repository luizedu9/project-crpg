namespace Crpg.Core.Items;

/// <summary>Kind of ammunition an ability needs and an ammunition item provides (spec §3.12).</summary>
public enum AmmoType
{
    /// <summary>Shot by bows.</summary>
    Arrow,

    /// <summary>Small objects flung by kinetic force (Fling, MAGIC_SPEC §7.4): Scraps, Iron Ball.</summary>
    Shot,
}
