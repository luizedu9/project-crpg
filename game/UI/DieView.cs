using Crpg.Core.Dice;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Code-only die (PROJECT_SPEC §10 allows code trees for tiny dynamic nodes): tumbles showing random faces, then lands on its
/// value. Without a texture it draws a placeholder polygon by die type (d4 triangle, d6 square, d8 diamond, d10 kite,
/// d12 pentagon, d20 hexagon, others octagon); with one it draws the texture behind the number.
/// </summary>
public partial class DieView : Control
{
    private const float DieSize = 58f;
    private const double FlickerSeconds = 0.06;
    private static readonly Color Body = new(0.133f, 0.133f, 0.133f);
    private static readonly Color Edge = new(0.89f, 0.78f, 0.671f);
    private static readonly Color Text = Colors.White;

    private DieResult _die;
    private Texture2D? _texture;
    private Color _highlight = Edge;
    private Color? _tint;
    private int _shown;
    private bool _rolling;
    private double _flicker;
    private double _time;

    /// <summary>A die that will land on <paramref name="die"/>; <paramref name="texture"/> replaces the placeholder shape.</summary>
    public static DieView Create(DieResult die, Texture2D? texture)
    {
        var view = new DieView { _die = die, _texture = texture, _shown = die.Value };
        view.CustomMinimumSize = new Vector2(DieSize, DieSize);
        view.MouseFilter = MouseFilterEnum.Ignore;
        return view;
    }

    /// <summary>Outline and number color once landed (gold for a natural 20, red for a natural 1).</summary>
    public void SetHighlight(Color color) => _highlight = color;

    /// <summary>Outline and number color while tumbling and once landed: a damage die's type color.</summary>
    public void SetTint(Color color)
    {
        _tint = color;
        _highlight = color;
    }

    /// <summary>Starts tumbling (random faces, wobble) until <see cref="Land"/>.</summary>
    public void StartRolling()
    {
        _rolling = true;
        _shown = (int)GD.RandRange(1, _die.Sides);
        QueueRedraw();
    }

    /// <summary>Stops on the real face with a small bounce.</summary>
    public void Land()
    {
        _rolling = false;
        _shown = _die.Value;
        Rotation = 0;
        Scale = new Vector2(1.35f, 1.35f);
        CreateTween().TweenProperty(this, "scale", Vector2.One, 0.18).SetTrans(Tween.TransitionType.Back)
            .SetEase(Tween.EaseType.Out);
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Ready() => Resized += () => PivotOffset = Size / 2;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!_rolling)
        {
            return;
        }

        _time += delta;
        _flicker += delta;
        Rotation = Mathf.Sin((float)_time * 24f) * 0.4f;
        if (_flicker >= FlickerSeconds)
        {
            _flicker = 0;
            _shown = (int)GD.RandRange(1, _die.Sides);
            QueueRedraw();
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        var center = Size / 2;
        var radius = Mathf.Min(Size.X, Size.Y) / 2 - 2;
        var edge = _rolling ? _tint ?? Edge : _highlight;
        var textOffset = 0f;
        if (_texture is not null)
        {
            DrawTextureRect(_texture, new Rect2(Vector2.Zero, Size), tile: false, _tint ?? Colors.White);
        }
        else
        {
            var points = Shape(_die.Sides, center, radius);
            DrawColoredPolygon(points, Body);
            DrawPolyline([.. points, points[0]], edge, 2.5f, antialiased: true);
            var facet = edge with { A = 0.35f };
            if (_die.Sides == 20)
            {
                DrawPolyline([points[0], points[2], points[4], points[0]], facet, 1.5f, antialiased: true);
            }
            else if (_die.Sides == 8)
            {
                DrawLine(points[1], points[3], facet, 1.5f, antialiased: true); // left–right corners: two facets
            }

            textOffset = _die.Sides == 4 ? radius * 0.2f : 0f; // a triangle is roomier below its middle
        }

        var font = ThemeDB.FallbackFont;
        const int fontSize = 22; // same for every die, one or two digits
        var text = _shown.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var textSize = font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize);
        // Digits are about 0.7 × ascent tall, so this baseline centers them on the die.
        var origin = new Vector2(center.X - textSize.X / 2, center.Y + textOffset + font.GetAscent(fontSize) * 0.36f);
        DrawStringOutline(font, origin, text, HorizontalAlignment.Left, -1, fontSize, 4, Colors.Black);
        DrawString(font, origin, text, HorizontalAlignment.Left, -1, fontSize, _rolling ? _tint ?? Text : _highlight == Edge ? Text : _highlight);
    }

    /// <summary>
    /// The placeholder outline for a die with <paramref name="sides"/> sides, scaled so its bounding box fills the same
    /// square (2 × <paramref name="radius"/>, times a per-shape fill so a full square doesn't look heavier) and centered
    /// on <paramref name="center"/> — every die lines up and looks the same size.
    /// </summary>
    private static Vector2[] Shape(int sides, Vector2 center, float radius)
    {
        var (unit, fill) = sides switch
        {
            4 => (Regular(3, -90f), 1f),
            6 => (Regular(4, 45f), 0.82f),
            8 => (Regular(4, -90f), 1f),
            10 => (new[] { new Vector2(0, -1), new Vector2(0.85f, -0.1f), new Vector2(0, 1), new Vector2(-0.85f, -0.1f) }, 1f),
            12 => (Regular(5, -90f), 0.95f),
            20 => (Regular(6, -90f), 1f),
            _ => (Regular(8, 22.5f), 0.95f),
        };
        var min = unit[0];
        var max = unit[0];
        foreach (var p in unit)
        {
            min = min.Min(p);
            max = max.Max(p);
        }

        var extent = max - min;
        var scale = 2 * radius * fill / Mathf.Max(extent.X, extent.Y);
        var middle = (min + max) / 2;
        return unit.Select(p => center + (p - middle) * scale).ToArray();
    }

    private static Vector2[] Regular(int corners, float startDegrees)
    {
        var points = new Vector2[corners];
        for (var i = 0; i < corners; i++)
        {
            var angle = Mathf.DegToRad(startDegrees + 360f * i / corners);
            points[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        return points;
    }
}
