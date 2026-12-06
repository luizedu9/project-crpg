using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// A labelled bar for one magic pool (PROJECT_SPEC §5), filling from the left.
/// </summary>
public partial class ResourceBar : Control
{
    private const float LabelWidth = 80;
    private const float ValueWidth = 44;
    private const float BarHeight = 10;
    private static readonly Color Track = new(0.15f, 0.15f, 0.18f);

    private string _title = "";
    private ResourcePool _pool;
    private Color _fill = Colors.White;

    /// <inheritdoc />
    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(260, 18);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Displays <paramref name="pool"/> under <paramref name="title"/>, filled with <paramref name="fill"/>.</summary>
    public void SetPool(string title, ResourcePool pool, Color fill)
    {
        _title = title;
        _pool = pool;
        _fill = fill;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        var font = GetThemeDefaultFont();
        var fontSize = GetThemeDefaultFontSize();
        var baseline = (Size.Y + fontSize * 0.7f) / 2;
        DrawString(font, new Vector2(0, baseline), _title, HorizontalAlignment.Left, LabelWidth, fontSize);
        var bar = new Rect2(LabelWidth, (Size.Y - BarHeight) / 2, Size.X - LabelWidth - ValueWidth, BarHeight);
        DrawRect(bar, Track);
        var span = Math.Max(1, _pool.Max - _pool.Min);
        DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * (_pool.Value - _pool.Min) / span, BarHeight)), _fill);

        var text = $"{_pool.Value}/{_pool.Max}";
        DrawString(font, new Vector2(bar.End.X, baseline), text, HorizontalAlignment.Right, ValueWidth, fontSize);
    }
}
