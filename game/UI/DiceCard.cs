using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Code-only card for one <see cref="DiceRolled"/>: title (what for), subtitle (who → whom), the dice, then — once
/// landed — the modifier, total and verdict (HIT / MISS / CRITICAL!).
/// </summary>
public partial class DiceCard : PanelContainer
{
    private static readonly Color Gold = new(1f, 0.835f, 0.063f);
    private static readonly Color Hit = new(0.294f, 0.941f, 0.353f);
    private static readonly Color Miss = new(1f, 0.384f, 0.384f);
    private static readonly Color Muted = new(0.733f, 0.733f, 0.733f);

    private readonly List<DieView> _dice = [];
    private DiceRolled _roll = null!;
    private Label _result = null!;
    private Control _sum = null!;
    private Label? _hint;

    /// <summary>Builds the card; <paramref name="textureFor"/> maps die sides to a texture (null = placeholder shape).</summary>
    public static DiceCard Create(DiceRolled roll, string subtitle, Func<int, Texture2D?> textureFor)
    {
        ArgumentNullException.ThrowIfNull(roll);
        ArgumentNullException.ThrowIfNull(textureFor);
        var card = new DiceCard { _roll = roll, MouseFilter = MouseFilterEnum.Ignore };
        card.AddThemeStyleboxOverride("panel", Style());
        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", 6);
        card.AddChild(column);
        column.AddChild(MakeLabel(DiceRollText.Title(roll), 18, Colors.White));
        column.AddChild(MakeLabel(subtitle, 13, Muted));

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 8);
        column.AddChild(row);
        var tint = DamageColors.For(DamageColors.TypeOf(roll)); // damage dice and modifier in the type's colour
        foreach (var die in roll.Dice)
        {
            var view = DieView.Create(die, textureFor(die.Sides));
            if (tint is { } dieTint)
            {
                view.SetTint(dieTint);
            }

            card._dice.Add(view);
            row.AddChild(view);
        }

        var sum = new HBoxContainer { Modulate = Colors.Transparent };
        sum.AddThemeConstantOverride("separation", 6);
        if (DiceRollText.Modifier(roll.Modifier) is { Length: > 0 } modifier)
        {
            sum.AddChild(MakeLabel(modifier, 20, tint ?? Muted));
        }

        sum.AddChild(MakeLabel(DiceRollText.Total(roll.Total), 24, tint ?? Colors.White));
        row.AddChild(sum);
        card._sum = sum;

        var verdict = DiceRollText.Outcome(roll);
        card._result = MakeLabel(verdict, 20, Colors.White);
        card._result.Modulate = Colors.Transparent;
        card._result.Visible = verdict.Length > 0;
        column.AddChild(card._result);
        return card;
    }

    /// <summary>Fades the card in and starts every die tumbling.</summary>
    public void StartRolling()
    {
        Modulate = Colors.Transparent;
        CreateTween().TweenProperty(this, "modulate:a", 1f, 0.15);
        foreach (var die in _dice)
        {
            die.StartRolling();
        }
    }

    /// <summary>Lands every die on its face and reveals the total and the verdict.</summary>
    public void Land()
    {
        var natural20 = false;
        var natural1 = false;
        if (_roll.Check is not null && _roll.Dice.Count == 1)
        {
            natural20 = _roll.Check.Critical;
            natural1 = !_roll.Check.Success && _roll.Dice[0].Value == 1;
        }

        foreach (var die in _dice)
        {
            if (natural20 || natural1)
            {
                die.SetHighlight(natural20 ? Gold : Miss);
            }

            die.Land();
        }

        _result.AddThemeColorOverride("font_color", _roll.Check switch
        {
            { Critical: true } => Gold,
            { Success: true } => Hit,
            _ => Miss,
        });
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_sum, "modulate", Colors.White, 0.15);
        tween.TweenProperty(_result, "modulate", Colors.White, 0.15);
    }

    /// <summary>A small line under the card (e.g. "Space ▸" while waiting for a key); removed by <see cref="HideHint"/>.</summary>
    public void ShowHint(string text)
    {
        HideHint();
        _hint = MakeLabel(text, 12, Muted);
        GetChild(0).AddChild(_hint);
    }

    /// <summary>Removes the hint line, if any.</summary>
    public void HideHint()
    {
        _hint?.QueueFree();
        _hint = null;
    }

    private static Label MakeLabel(string text, int fontSize, Color color)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 4);
        return label;
    }

    private static StyleBoxFlat Style()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.067f, 0.067f, 0.067f),
            BorderColor = new Color(0.89f, 0.78f, 0.671f, 0.8f),
        };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(10);
        style.SetContentMarginAll(14);
        return style;
    }
}
