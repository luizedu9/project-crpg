using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>Code-only floating label (PROJECT_SPEC §10 allows code trees for tiny dynamic nodes): rises, fades, frees itself.</summary>
public partial class FloatingText : Node2D
{
    private string _text = "";
    private Color _color;
    private int _fontSize;

    /// <summary>Creates the label and starts its rise/fade over <paramref name="seconds"/>.</summary>
    public static FloatingText Spawn(Node parent, Vector2 position, string text, Color color, int fontSize, float rise, float seconds)
    {
        var label = new FloatingText { Position = position, _text = text, _color = color, _fontSize = fontSize, ZIndex = 10 };
        parent.AddChild(label);
        var tween = label.CreateTween().SetParallel();
        tween.TweenProperty(label, "position", position + new Vector2(0, -rise), seconds).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(label, "modulate:a", 0f, seconds).SetEase(Tween.EaseType.In);
        tween.Chain().TweenCallback(Callable.From(label.QueueFree));
        return label;
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        var font = ThemeDB.FallbackFont;
        var width = font.GetStringSize(_text, HorizontalAlignment.Left, -1, _fontSize).X;
        var origin = new Vector2(-width / 2, 0);
        DrawStringOutline(font, origin, _text, HorizontalAlignment.Left, -1, _fontSize, 4, Colors.Black);
        DrawString(font, origin, _text, HorizontalAlignment.Left, -1, _fontSize, _color);
    }
}
