using System.Globalization;
using System.Text.RegularExpressions;

namespace Crpg.Core.Dice;

/// <summary>A dice expression <c>NdS+B</c>: roll <see cref="Count"/> dice with <see cref="Sides"/> sides, add <see cref="Bonus"/> (Rulebook §2.1).</summary>
public readonly record struct DiceExpression
{
    private static readonly Regex Pattern = new(
        @"^\s*(\d+)\s*[dD]\s*(\d+)\s*(?:([+-])\s*(\d+))?\s*$", RegexOptions.CultureInvariant);

    /// <summary>Creates an expression; throws when <paramref name="count"/> or <paramref name="sides"/> is below 1.</summary>
    public DiceExpression(int count, int sides, int bonus = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(sides, 1);
        Count = count;
        Sides = sides;
        Bonus = bonus;
    }

    /// <summary>Number of dice.</summary>
    public int Count { get; }

    /// <summary>Sides per die.</summary>
    public int Sides { get; }

    /// <summary>Flat bonus (may be negative).</summary>
    public int Bonus { get; }

    /// <summary>Lowest possible total: every die rolls 1.</summary>
    public int Min => Count + Bonus;

    /// <summary>Highest possible total: every die rolls its maximum.</summary>
    public int Max => (Count * Sides) + Bonus;

    /// <summary>Parses <c>"2d6+1"</c>, <c>"1d8"</c>, <c>"1d4-1"</c>; throws <see cref="FormatException"/> otherwise.</summary>
    public static DiceExpression Parse(string text) => TryParse(text, out var result)
        ? result
        : throw new FormatException($"'{text}' is not a dice expression like '2d6+1'.");

    /// <summary>Parses like <see cref="Parse"/>; returns false instead of throwing.</summary>
    public static bool TryParse(string? text, out DiceExpression result)
    {
        result = default;
        var match = text is null ? null : Pattern.Match(text);
        if (match is null || !match.Success
            || !TryParseNumber(match.Groups[1].Value, out var count)
            || !TryParseNumber(match.Groups[2].Value, out var sides)
            || count < 1 || sides < 1)
        {
            return false;
        }

        var bonus = 0;
        if (match.Groups[4].Success && !TryParseNumber(match.Groups[4].Value, out bonus))
        {
            return false;
        }

        result = new DiceExpression(count, sides, match.Groups[3].Value == "-" ? -bonus : bonus);
        return true;
    }

    /// <summary>
    /// Rolls <see cref="Count"/> × <paramref name="diceMultiplier"/> dice and adds <see cref="Bonus"/> once
    /// (a critical uses multiplier 2: <c>1d8+3</c> → <c>2d8+3</c>). Each die is appended to <paramref name="faces"/>
    /// when given.
    /// </summary>
    public int Roll(IDiceRoller roller, int diceMultiplier = 1, ICollection<DieResult>? faces = null)
    {
        ArgumentNullException.ThrowIfNull(roller);
        ArgumentOutOfRangeException.ThrowIfLessThan(diceMultiplier, 1);
        var total = Bonus;
        for (var i = 0; i < Count * diceMultiplier; i++)
        {
            var face = roller.Roll(Sides);
            faces?.Add(new DieResult(Sides, face));
            total += face;
        }

        return total;
    }

    /// <summary>
    /// The dice <paramref name="steps"/> sizes bigger (Rulebook §3.4): each step adds <paramref name="sidesPerStep"/>
    /// sides (<c>d4 → d6 → d8 → d10 → d12 → d14</c>); count and bonus unchanged. Dice below <c>d4</c> (an aid's fixed
    /// <c>1d1</c>) and 0 steps stay as they are.
    /// </summary>
    public DiceExpression Stepped(int steps, int sidesPerStep = 2) =>
        steps <= 0 || Sides < 4 ? this : new DiceExpression(Count, Sides + (steps * sidesPerStep), Bonus);

    /// <summary>Canonical text, e.g. <c>1d8+3</c>.</summary>
    public override string ToString() => Bonus switch
    {
        0 => $"{Count}d{Sides}",
        > 0 => $"{Count}d{Sides}+{Bonus}",
        _ => $"{Count}d{Sides}{Bonus}",
    };

    private static bool TryParseNumber(string text, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
}
