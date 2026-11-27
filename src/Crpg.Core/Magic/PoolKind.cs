namespace Crpg.Core.Magic;

/// <summary>The three resource pools every unit has (Rulebook §3.2).</summary>
public enum PoolKind
{
    /// <summary>0…the unit's max mana; spent by spells, never regenerates.</summary>
    Mana,

    /// <summary>0…8 + Might, earned by Strides and weapon hits; never decays (Rulebook §9.4).</summary>
    Kinetic,

    /// <summary>−6…+6 signed body temperature; moves 1 toward 0 at the end of the unit's turn.</summary>
    Thermal,
}
