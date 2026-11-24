namespace Crpg.Game.Data;

/// <summary>The area of a spell in content (<see cref="SpellResource.AreaShape"/>; MAGIC_SPEC §7.21).</summary>
public enum SpellAreaShape
{
    /// <summary>A single target.</summary>
    None,

    /// <summary>Every cell within <see cref="SpellResource.AreaSize"/> of the clicked cell (Fireball: 1).</summary>
    Radius,

    /// <summary>A cone from the caster toward the clicked cell, <see cref="SpellResource.AreaSize"/> long (Cone of Cold: 3).</summary>
    Cone,

    /// <summary>A straight line from the caster toward the clicked cell, <see cref="SpellResource.AreaSize"/> long (Wave: 4).</summary>
    Line,
}
