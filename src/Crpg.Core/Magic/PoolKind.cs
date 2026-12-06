namespace Crpg.Core.Magic;

/// <summary>
/// The resource pools a unit may have (Rulebook §9.2): Mana always; Kinetic, Heat and the three components only with a
/// spell that uses them (<c>Unit.HasPool</c>).
/// </summary>
public enum PoolKind
{
    /// <summary>0…the unit's max mana; spent by spells, never regenerates.</summary>
    Mana,

    /// <summary>0…8 + Might, earned by Strides and weapon hits; never decays (Rulebook §9.4).</summary>
    Kinetic,

    /// <summary>0…7 + Resilience (+ gear): cold spells gain it, fire spells spend it; never decays (Rulebook §9.5).</summary>
    Heat,

    /// <summary>0…3 (+ Alembic Bracers): triggers reactions — acid, fuel, explosions; full every combat (Rulebook §9.8).</summary>
    Catalyst,

    /// <summary>0…3 (+ Alembic Bracers): dissolves and carries — poisons, cleansing; full every combat (Rulebook §9.8).</summary>
    Solvent,

    /// <summary>0…3 (+ Alembic Bracers): fixes what was loose — healing, hardening; full every combat (Rulebook §9.8).</summary>
    Precipitate,
}
