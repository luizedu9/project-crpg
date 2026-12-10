using System.Globalization;
using System.Text.RegularExpressions;

namespace Crpg.Core.Dice;

/// <summary>Dice written inside rules text (a spell's or a condition's one line).</summary>
public static class DiceText
{
    private static readonly Regex DicePattern = new(@"\b(\d+)d(\d+)\b", RegexOptions.CultureInvariant);

    /// <summary>
    /// <paramref name="text"/> with every <c>NdS</c> written in it <paramref name="steps"/> sizes bigger
    /// (<see cref="DiceExpression.Stepped"/>, Rulebook §3.4): <c>"1d8 + Might Fire"</c> at 1 step is
    /// <c>"1d10 + Might Fire"</c>. A bare <c>d20</c> (no count) is left alone.
    /// </summary>
    public static string Stepped(string text, int steps, int sidesPerStep = 2)
    {
        ArgumentNullException.ThrowIfNull(text);
        return steps <= 0
            ? text
            : DicePattern.Replace(text, m =>
            {
                var count = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                var sides = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                return count < 1 || sides < 1 ? m.Value : new DiceExpression(count, sides).Stepped(steps, sidesPerStep).ToString();
            });
    }
}
