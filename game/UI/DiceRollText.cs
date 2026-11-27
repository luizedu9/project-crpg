using System.Globalization;
using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Units;

namespace Crpg.Game.UI;

/// <summary>Labels for a dice card (<see cref="DiceCard"/>); text only, no rules.</summary>
public static class DiceRollText
{
    /// <summary>What the roll was for: <c>Against Defense 14</c>, <c>Damage (fire)</c>, <c>Healing</c>, <c>Mana</c>, …</summary>
    public static string Title(DiceRolled roll) => roll.Purpose switch
    {
        RollPurpose.Initiative => "Initiative",
        RollPurpose.Attack => roll.Check is { } check ? $"Against Defense {check.TargetNumber}" : "Attack",
        RollPurpose.Damage => $"Damage{TypeText(roll.DamageType)}",
        RollPurpose.CollisionDamage => $"Collision damage{TypeText(roll.DamageType)}",
        RollPurpose.OverloadDamage => "Overload damage",
        RollPurpose.Healing => "Healing",
        RollPurpose.ManaRestore => "Mana",
        RollPurpose.Absorb => "Absorbed",
        RollPurpose.PoisonDamage => "Poison (Chemical)",
        RollPurpose.ReagentRoll => "Refine: 1 Vitriol · 2 Naphtha · 3 Lime · 4 Salts",
        _ => roll.Purpose.ToString(),
    };

    /// <summary>Who rolled, and at whom: <c>Emberwarden → Ash-Kin Marauder</c> or <c>Emberwarden</c>.</summary>
    public static string Subtitle(DiceRolled roll, Func<UnitId, string> name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return roll.Target is { } target && target != roll.Roller
            ? $"{name(roll.Roller)} → {name(target)}"
            : name(roll.Roller);
    }

    /// <summary>The flat part shown after the dice: <c>+3</c>, <c>−1</c>, or empty for 0.</summary>
    public static string Modifier(int modifier) => modifier switch
    {
        0 => "",
        > 0 => "+" + modifier.ToString(CultureInfo.InvariantCulture),
        _ => "−" + (-modifier).ToString(CultureInfo.InvariantCulture),
    };

    /// <summary><c>= 14</c>.</summary>
    public static string Total(int total) => "= " + total.ToString(CultureInfo.InvariantCulture);

    /// <summary>The verdict of a roll against a number: <c>CRITICAL!</c>, <c>HIT</c>, <c>MISS</c>; empty without a check.</summary>
    public static string Outcome(RollCheck? check) => check switch
    {
        null => "",
        { Critical: true } => "CRITICAL!",
        { Success: true } => "HIT",
        { Graze: true } => "GRAZE",
        _ => "MISS",
    };

    private static string TypeText(DamageType? type) =>
        type is null ? "" : $" ({type.Value.ToString().ToLowerInvariant()})";
}
