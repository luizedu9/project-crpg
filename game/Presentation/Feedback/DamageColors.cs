using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>
/// The colour of each damage type (Rulebook §2.3), shared by floating numbers, dice and damage text: Fire red, Ice
/// frost, Electric blue, Chemical green, Luminous gold, Physical rust brown.
/// </summary>
public static class DamageColors
{
    /// <summary>Physical.</summary>
    public static readonly Color Physical = new("bf7f3f");

    /// <summary>Fire.</summary>
    public static readonly Color Fire = new("ff3c0a");

    /// <summary>Ice.</summary>
    public static readonly Color Ice = new("91ebff");

    /// <summary>Electric.</summary>
    public static readonly Color Electric = new("4aa4ff");

    /// <summary>Chemical.</summary>
    public static readonly Color Chemical = new("96dc19");

    /// <summary>Luminous.</summary>
    public static readonly Color Luminous = new("ffd510");

    /// <summary>The colour of <paramref name="type"/>; null without a type.</summary>
    public static Color? For(DamageType? type) => type switch
    {
        DamageType.Physical => Physical,
        DamageType.Fire => Fire,
        DamageType.Ice => Ice,
        DamageType.Electric => Electric,
        DamageType.Chemical => Chemical,
        DamageType.Luminous => Luminous,
        _ => null,
    };

    /// <summary>The damage type of a damage roll (poison is Chemical, an electrified cell Electric); null for other rolls.</summary>
    public static DamageType? TypeOf(DiceRolled roll) => roll.Purpose switch
    {
        RollPurpose.Damage or RollPurpose.CollisionDamage or RollPurpose.OverloadDamage => roll.DamageType,
        RollPurpose.PoisonDamage => roll.DamageType ?? DamageType.Chemical,
        RollPurpose.ShockDamage => roll.DamageType ?? DamageType.Electric,
        _ => null,
    };
}
