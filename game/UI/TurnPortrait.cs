using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// One entry of the <see cref="TurnOrderBar"/>: the unit's portrait (initials on a tinted square when it has none) in a
/// faction-colored frame, with its HP below and a dot for its reaction (violet = ready, dark = spent). The acting unit's
/// frame is gold and larger.
/// </summary>
public partial class TurnPortrait : PanelContainer
{
    private const int BorderWidth = 2;
    private const int ActiveBorderWidth = 3;
    private const int ReactionDotSize = 7;
    private static readonly Color ReactionReady = new(0.7f, 0.35f, 0.95f);
    private static readonly Color ReactionSpent = new(0.2f, 0.2f, 0.22f);
    private StyleBoxFlat _frame = null!;
    private Control _art = null!;
    private Label? _initials;
    private Label _hp = null!;
    private ColorRect _reaction = null!;
    private Color _factionColor;
    private int _maxHp;

    /// <summary>The unit shown.</summary>
    public UnitId Id { get; private set; }

    /// <summary>Builds a portrait for <paramref name="id"/>; <paramref name="picture"/> null shows the name's initials.</summary>
    public static TurnPortrait Create(UnitId id, string name, Texture2D? picture, int hp, int maxHp, Color factionColor)
    {
        var portrait = new TurnPortrait { Id = id, _factionColor = factionColor, _maxHp = maxHp };
        portrait.Build(name, picture);
        portrait.SetHealth(hp);
        return portrait;
    }

    /// <summary>Shows whether the unit's reaction is available (violet dot) or spent (dark dot).</summary>
    public void SetReaction(bool ready) => _reaction.Color = ready ? ReactionReady : ReactionSpent;

    /// <summary>Shows <paramref name="hp"/> against the max HP.</summary>
    public void SetHealth(int hp) => _hp.Text = $"{hp}/{_maxHp}";

    /// <summary>Sizes the picture to <paramref name="side"/> pixels; the active unit gets <paramref name="activeColor"/>.</summary>
    public void SetActive(bool active, float side, Color activeColor)
    {
        _art.CustomMinimumSize = new Vector2(side, side);
        _frame.BorderColor = active ? activeColor : _factionColor;
        _frame.SetBorderWidthAll(active ? ActiveBorderWidth : BorderWidth);
        _initials?.AddThemeFontSizeOverride("font_size", (int)(side * 0.4f));
    }

    private void Build(string name, Texture2D? picture)
    {
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _frame = new StyleBoxFlat
        {
            BgColor = new Color(0.08f, 0.09f, 0.12f, 0.95f),
            BorderColor = _factionColor,
        };
        _frame.SetBorderWidthAll(BorderWidth);
        _frame.SetCornerRadiusAll(4);
        _frame.SetContentMarginAll(3);
        AddThemeStyleboxOverride("panel", _frame);

        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 1);
        AddChild(column);

        _art = picture is null ? InitialsArt(name) : new TextureRect
        {
            Texture = picture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        column.AddChild(_art);

        var footer = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        footer.AddThemeConstantOverride("separation", 4);
        column.AddChild(footer);
        _hp = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        _hp.AddThemeFontSizeOverride("font_size", 13);
        footer.AddChild(_hp);
        _reaction = new ColorRect
        {
            CustomMinimumSize = new Vector2(ReactionDotSize, ReactionDotSize),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        footer.AddChild(_reaction);
        SetReaction(true);
    }

    private Control InitialsArt(string name)
    {
        var square = new ColorRect { Color = _factionColor.Darkened(0.65f), MouseFilter = MouseFilterEnum.Ignore };
        _initials = new Label
        {
            Text = Initials(name),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _initials.AddThemeColorOverride("font_color", _factionColor);
        _initials.SetAnchorsPreset(LayoutPreset.FullRect);
        square.AddChild(_initials);
        return square;
    }

    private static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length switch
        {
            0 => "?",
            1 => words[0][..Math.Min(2, words[0].Length)],
            _ => $"{words[0][0]}{words[1][0]}",
        };
    }
}
