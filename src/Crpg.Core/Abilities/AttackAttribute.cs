namespace Crpg.Core.Abilities;

/// <summary>The attribute an ability adds to its d20 (Rulebook §2.2, the Attack column of every table).</summary>
public enum AttackAttribute
{
    /// <summary><c>d20 + Finesse</c>: weapons and most physical abilities.</summary>
    Finesse,

    /// <summary><c>d20 + Intellect</c>.</summary>
    Intellect,

    /// <summary>No roll (<c>—</c>): the ability's effects apply without an attack roll.</summary>
    None,
}
