using System.Globalization;
using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Units;

namespace Crpg.Game.UI;

/// <summary>Labels for a dice card (<see cref="DiceCard"/>); text only, no rules.</summary>
public static class DiceRollText
{
    /// <summary>
    /// What the roll was for: <c>Against Defense 14</c>, <c>Against each Defense</c> (an area's one d20, Rulebook §4.7),
    /// <c>Damage (fire)</c>, <c>Healing</c>, <c>Mana</c>, …
    /// </summary>
    public static string Title(DiceRolled roll) => roll.Purpose switch
    {
        RollPurpose.Initiative => "Initiative",
        RollPurpose.Attack when roll.Shared => "Against each Defense",
        RollPurpose.Attack => roll.Check is { } check ? $"Against Defense {check.TargetNumber}" : "Attack",
        RollPurpose.Damage => $"Damage{TypeText(roll.DamageType)}",
        RollPurpose.CollisionDamage => $"Collision damage{TypeText(roll.DamageType)}",
        RollPurpose.OverloadDamage => "Overload damage",
        RollPurpose.Healing => "Healing",
        RollPurpose.ManaRestore => "Mana",
        RollPurpose.Absorb => "Absorbed",
        RollPurpose.PoisonDamage => "Poison (Chemical)",
        RollPurpose.ShockDamage => "Electrified cell (Electric)",
        _ => roll.Purpose.ToString(),
    };

    /// <summary>
    /// Who rolled, and at whom: <c>Emberwarden → Ash-Kin Marauder</c>, <c>Emberwarden → area</c> (an area's one roll) or
    /// <c>Emberwarden</c>.
    /// </summary>
    public static string Subtitle(DiceRolled roll, Func<UnitId, string> name)
    {
        ArgumentNullException.ThrowIfNull(roll);
        ArgumentNullException.ThrowIfNull(name);
        return roll.Shared ? $"{name(roll.Roller)} → area"
            : roll.Target is { } target && target != roll.Roller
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

    /// <summary>
    /// The verdict on the card: <see cref="Outcome(RollCheck?)"/>; for an area's one d20 only what holds for every unit
    /// (<c>CRITICAL!</c> on a natural 20, <c>MISS</c> on a natural 1) — each unit's own result floats over it.
    /// </summary>
    public static string Outcome(DiceRolled roll)
    {
        ArgumentNullException.ThrowIfNull(roll);
        if (!roll.Shared || roll.Check is not { } check)
        {
            return Outcome(roll.Check);
        }

        return check.Critical ? Outcome(check)
            : roll.Dice.Count == 1 && roll.Dice[0].Value == 1 ? "MISS"
            : "";
    }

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
