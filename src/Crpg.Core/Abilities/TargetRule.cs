namespace Crpg.Core.Abilities;

/// <summary>What an ability may target (PROJECT_SPEC §4.2). v1 attacks use <see cref="Enemy"/>.</summary>
public enum TargetRule
{
    /// <summary>A living unit of another faction.</summary>
    Enemy,

    /// <summary>A living unit of the same faction, other than the user.</summary>
    Ally,

    /// <summary>The user's own cell.</summary>
    Self,

    /// <summary>Any living unit.</summary>
    AnyUnit,

    /// <summary>Any cell.</summary>
    Cell,

    /// <summary>Any living unit except the user (ally or enemy).</summary>
    OtherUnit,

    /// <summary>The user or a living unit of its faction (reaction spells: Accelerate Shot, Deflect).</summary>
    SelfOrAlly,

    /// <summary>A Downed unit of the user's faction (aid abilities, Rulebook §3.3).</summary>
    DownedAlly,
}
