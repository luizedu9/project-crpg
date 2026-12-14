namespace Crpg.Game.Data;

/// <summary>The area of a spell in content (<see cref="SpellResource.AreaShape"/>; Rulebook §4.7).</summary>
public enum SpellAreaShape
{
    /// <summary>A single target.</summary>
    None,

    /// <summary>Every cell within <see cref="SpellResource.AreaSize"/> of the clicked cell (Flashpoint: 1).</summary>
    Radius,

    /// <summary>A cone from the caster toward the clicked cell, <see cref="SpellResource.AreaSize"/> long (Endothermic Cone: 3).</summary>
    Cone,

    /// <summary>A straight line from the caster toward the clicked cell, <see cref="SpellResource.AreaSize"/> long (Flame Line: 4).</summary>
    Line,

    /// <summary>A 2×2 block with the clicked cell as a corner, toward the caster (Rulebook §4.7; Oil Slick).</summary>
    Square,

    /// <summary>A line from the caster through the clicked cell at any angle, <see cref="SpellResource.AreaSize"/> long (Lightning Bolt: 10).</summary>
    Ray,
}
