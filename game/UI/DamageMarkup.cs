using System.Text.RegularExpressions;
using Crpg.Core.Abilities;
using Crpg.Game.Presentation.Feedback;

namespace Crpg.Game.UI;

/// <summary>
/// Turns plain tooltip text into BBCode for a <c>RichTextLabel</c>, colouring each typed damage by its type
/// (<see cref="DamageColors"/>): dice with their Might and type (<c>2d8 + Might Ice</c>, <c>+1d6 Chemical</c>) and damage
/// ranges (<c>5–14 Fire dmg</c>). Text only, no rules.
/// </summary>
public static partial class DamageMarkup
{
    /// <summary>
    /// <paramref name="text"/> with its brackets escaped and every typed damage wrapped in <c>[color]</c>.
    /// </summary>
    public static string Colorize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var escaped = text.Replace("[", "[lb]", StringComparison.Ordinal);
        return Damage().Replace(escaped, match =>
        {
            var type = Enum.Parse<DamageType>(match.Groups["type"].Value);
            return DamageColors.For(type) is { } color ? $"[color=#{color.ToHtml(false)}]{match.Value}[/color]" : match.Value;
        });
    }

    // Dice (1d6, +2d6, 1d8+1) with optional "+ Might" / "+ your Might", or a range (5–14), then the type.
    [GeneratedRegex(
        @"(?<![\w])(?:\+?\d*d\d+(?:[+−-]\d+)?(?: \+ \d*d\d+)*(?: \+ (?:your )?Might)?|\d+–\d+) "
        + @"(?<type>Physical|Fire|Ice|Electric|Chemical|Luminous)\b(?: dmg)?")]
    private static partial Regex Damage();
}
