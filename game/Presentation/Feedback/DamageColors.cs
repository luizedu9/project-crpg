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
    public static readonly Color Physical = new("c98b5a");

    /// <summary>Fire.</summary>
    public static readonly Color Fire = new("ff4433");

    /// <summary>Ice.</summary>
    public static readonly Color Ice = new("a8e6ff");

    /// <summary>Electric.</summary>
    public static readonly Color Electric = new("4d9bff");

    /// <summary>Chemical.</summary>
    public static readonly Color Chemical = new("7ddc4a");

    /// <summary>Luminous.</summary>
    public static readonly Color Luminous = new("ffd23f");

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
