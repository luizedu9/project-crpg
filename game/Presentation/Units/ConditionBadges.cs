using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>
/// Placeholder condition marks (Rulebook §7): a centered row of small chips above the health bar, one per active
/// condition — temperature included (<c>Sc</c> Scorched, <c>Cl</c> Chilled; Rulebook §9.6) — with a short label (<c>Pi</c>
/// Pinned, <c>Co</c> Corroded, <c>Cr2</c> Corruption ×2) tinted by kind — red
/// harmful, green helpful, blue neither (Wet, Charged, Levitated). Drawn by code; added by <see cref="UnitView"/>.
/// The HUD tooltip and unit panel carry the full text.
/// </summary>
public partial class ConditionBadges : Node2D
{
    private static readonly Dictionary<string, string> Labels = new()
    {
        ["arrested"] = "Ar", ["slow"] = "Sl", ["orbit_locked"] = "Or", ["levitated"] = "Lv", ["overheated"] = "Oh",
        ["frostbite"] = "Fb", ["scorched"] = "Sc", ["chilled"] = "Cl", ["frost_tip"] = "FT", ["searing_weapon"] = "SW",
        ["wet"] = "We", ["blind"] = "Bl",
        ["blinded"] = "Bl", ["charged"] = "Ch",
        ["dazzled"] = "Dz", ["veiled"] = "Ve", ["silenced"] = "Si", ["luminous_aura"] = "LA", ["pinned"] = "Pi", ["stoneskin"] = "Sk",
        ["venom_coating"] = "VC", ["poisoned"] = "Po", ["corroded"] = "Co", ["corruption"] = "Cr",
        ["capacitor"] = "Cp", ["stunned"] = "St", ["boosted"] = "Bo", ["hardened"] = "Hd", ["radiated"] = "Ra",
    };

    private static readonly HashSet<string> Helpful =
    [
        "frost_tip", "searing_weapon", "veiled", "luminous_aura",
        "stoneskin", "venom_coating", "capacitor", "boosted", "hardened",
    ];

    private static readonly HashSet<string> Neutral = ["wet", "charged", "levitated"];

    private readonly List<(string Id, string Text)> _shown = [];

    /// <summary>Harmful condition chip color.</summary>
    [Export] public Color HarmfulColor { get; set; } = new("bf3f3f");

    /// <summary>Helpful condition chip color.</summary>
    [Export] public Color HelpfulColor { get; set; } = new("1c8c4e");

    /// <summary>Chip color of conditions that are neither (Wet, Charged, Levitated).</summary>
    [Export] public Color NeutralColor { get; set; } = new("186abd");

    /// <summary>Label font size.</summary>
    [Export] public int FontSize { get; set; } = 10;

    /// <summary>Chip height in pixels; widths follow the label.</summary>
    [Export] public float ChipHeight { get; set; } = 12f;

    /// <summary>Pixels between chips.</summary>
    [Export] public float Gap { get; set; } = 2f;

    /// <summary>Number of conditions shown.</summary>
    public int Count => _shown.Count;

    /// <summary>
    /// Shows <paramref name="conditionId"/> (added at the end, or updated in place when already shown); a stacking
    /// condition's count (Capacitor) is appended as <c>×n</c>, ×1 included. Unknown ids use the name's initials.
    /// </summary>
    public void Set(string conditionId, string name, int stacks = 1)
    {
        var text = Labels.GetValueOrDefault(conditionId) ?? Initials(name);
        text = stacks > 1 || Stacking(conditionId) ? $"{text}×{stacks}" : text; // ×1 too: never read as turns
        var index = _shown.FindIndex(s => s.Id == conditionId);
        if (index >= 0)
        {
            _shown[index] = (conditionId, text);
        }
        else
        {
            _shown.Add((conditionId, text));
        }

        QueueRedraw();
    }

    /// <summary>Hides <paramref name="conditionId"/>; nothing when it isn't shown.</summary>
    public void Remove(string conditionId)
    {
        if (_shown.RemoveAll(s => s.Id == conditionId) > 0)
        {
            QueueRedraw();
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (_shown.Count == 0)
        {
            return;
        }

        var font = ThemeDB.FallbackFont;
        var widths = _shown.Select(s => font.GetStringSize(s.Text, HorizontalAlignment.Left, -1, FontSize).X + 4f).ToList();
        var x = -(widths.Sum() + (Gap * (widths.Count - 1))) / 2f;
        for (var i = 0; i < _shown.Count; i++)
        {
            var (id, text) = _shown[i];
            var rect = new Rect2(x, -ChipHeight / 2f, widths[i], ChipHeight);
            DrawRect(rect, ColorOf(id));
            DrawRect(rect, Colors.Black, filled: false, width: 1f);
            var baseline = new Vector2(x + 2f, (FontSize / 2f) - 1f);
            DrawString(font, baseline, text, HorizontalAlignment.Left, -1, FontSize, Colors.White);
            x += widths[i] + Gap;
        }
    }

    /// <summary>Whether <paramref name="conditionId"/> helps its bearer (green); the unit sheet tints its chips the same way.</summary>
    public static bool IsHelpful(string conditionId) => Helpful.Contains(conditionId);

    /// <summary>Whether <paramref name="conditionId"/> is neither harmful nor helpful (blue: Wet, Charged, Levitated).</summary>
    public static bool IsNeutral(string conditionId) => Neutral.Contains(conditionId);

    private Color ColorOf(string id) =>
        Helpful.Contains(id) ? HelpfulColor : Neutral.Contains(id) ? NeutralColor : HarmfulColor;

    private static string Initials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpperInvariant(w[0])));

    /// <summary>Whether the condition stacks (Rulebook §7: Capacitor, Corruption).</summary>
    public static bool Stacking(string conditionId) =>
        Crpg.Core.Conditions.ConditionCatalog.Default.All.Any(c => c.Id == conditionId && c.Stacks);
}
