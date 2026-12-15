using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// One entry of the <see cref="TurnOrderBar"/>: the unit's portrait (initials on a tinted square when it has none) in a
/// faction-colored frame, with its HP below and the reaction diamond in the picture's top-right corner (violet = ready,
/// dark = spent). The acting unit's frame is gold and larger.
/// </summary>
public partial class TurnPortrait : PanelContainer
{
    private const int BorderWidth = 2;
    private const int ActiveBorderWidth = 3;
    private const int ReactionIconSize = 14;
    private const string ReactionReadyPath = "res://assets/placeholder/ui/reaction_ready.png";
    private const string ReactionSpentPath = "res://assets/placeholder/ui/reaction_spent.png";
    private static Texture2D? _reactionReady;
    private static Texture2D? _reactionSpent;
    private StyleBoxFlat _frame = null!;
    private Control _art = null!;
    private Label? _initials;
    private Label _hp = null!;
    private TextureRect _reaction = null!;
    private Color _factionColor;

    /// <summary>The unit shown.</summary>
    public UnitId Id { get; private set; }

    /// <summary>Builds a portrait for <paramref name="id"/>; <paramref name="picture"/> null shows the name's initials.</summary>
    public static TurnPortrait Create(UnitId id, string name, Texture2D? picture, int hp, int maxHp, Color factionColor)
    {
        var portrait = new TurnPortrait { Id = id, _factionColor = factionColor };
        portrait.Build(name, picture);
        portrait.SetHealth(hp, maxHp);
        return portrait;
    }

    /// <summary>Shows whether the unit's reaction is available (violet diamond) or spent (dark diamond).</summary>
    public void SetReaction(bool ready)
    {
        _reactionReady ??= GD.Load<Texture2D>(ReactionReadyPath);
        _reactionSpent ??= GD.Load<Texture2D>(ReactionSpentPath);
        _reaction.Texture = ready ? _reactionReady : _reactionSpent;
    }

    /// <summary>Shows or hides the reaction diamond (the party panel shows it only for heroes in a fight).</summary>
    public void SetReactionVisible(bool visible) => _reaction.Visible = visible;

    /// <summary>Changes the frame's base color (the party panel shows a hero's state with it); applied on the next <see cref="SetActive"/>.</summary>
    public void SetFactionColor(Color color) => _factionColor = color;

    /// <summary>Swaps the picture (a unit's Heat looks, PROJECT_SPEC §6); a portrait showing initials keeps them.</summary>
    public void SetPicture(Texture2D? picture)
    {
        if (_art is TextureRect art && picture is not null)
        {
            art.Texture = picture;
        }
    }

    /// <summary>Shows <paramref name="hp"/> of <paramref name="maxHp"/> (the unit's current max: it grows with levels and gear).</summary>
    public void SetHealth(int hp, int maxHp) => _hp.Text = $"{hp}/{maxHp}";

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
            BgColor = new Color(0.059f, 0.098f, 0.176f),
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
            TextureFilter = TextureFilterEnum.Nearest, // pixel art, scaled up: keep it sharp (the HUD draws linear)
            MouseFilter = MouseFilterEnum.Ignore,
        };
        column.AddChild(_art);

        var footer = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        footer.AddThemeConstantOverride("separation", 4);
        column.AddChild(footer);
        _hp = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        _hp.AddThemeFontSizeOverride("font_size", 13);
        footer.AddChild(_hp);
        _reaction = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _reaction.SetAnchorsPreset(LayoutPreset.TopRight);
        _reaction.OffsetLeft = -ReactionIconSize;
        _reaction.OffsetBottom = ReactionIconSize;
        _art.AddChild(_reaction); // drawn over the picture's corner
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
