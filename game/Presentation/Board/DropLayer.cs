using Crpg.Core.Grid;
using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>
/// Markers for the drops on the ground (Rulebook §8.6): a loot sack in the lower-right corner of each cell that holds at
/// least one, bobbing gently over its shadow with a glint now and then. Computes nothing; the battle side gives the cells.
/// </summary>
public partial class DropLayer : Node2D
{
    private const string DefaultSackPath = "res://assets/placeholder/ui/loot_sack.png";
    private HashSet<GridPos> _cells = [];
    private GridLayout? _layout;
    private float _time;

    /// <summary>The sack sprite; when unset, <c>loot_sack.png</c> is loaded, and without it a plain circle is drawn.</summary>
    [Export] public Texture2D? SackTexture { get; set; }

    /// <summary>The fallback sack's fill.</summary>
    [Export] public Color SackColor { get; set; } = new(0.843f, 0.608f, 0.059f, 0.95f);

    /// <summary>The fallback sack's outline and tie.</summary>
    [Export] public Color OutlineColor { get; set; } = new(0.231f, 0.176f, 0.122f, 1f);

    /// <summary>Pixels the sack bobs up and down.</summary>
    [Export] public float BobHeight { get; set; } = 1.5f;

    /// <summary>Seconds between glints.</summary>
    [Export] public float GlintPeriod { get; set; } = 2.4f;

    /// <summary>Glint colour.</summary>
    [Export] public Color GlintColor { get; set; } = new(1f, 1f, 0.749f, 1f);

    /// <summary>Uses <paramref name="layout"/> for cell rectangles.</summary>
    public void Initialize(GridLayout layout) => _layout = layout;

    /// <inheritdoc />
    public override void _Ready()
    {
        if (SackTexture is null && ResourceLoader.Exists(DefaultSackPath))
        {
            SackTexture = GD.Load<Texture2D>(DefaultSackPath);
        }

        TextureFilter = TextureFilterEnum.Nearest;
    }

    /// <summary>Shows a marker on exactly <paramref name="cells"/>; empty hides them all.</summary>
    public void SetCells(IEnumerable<GridPos> cells)
    {
        var next = cells.ToHashSet();
        if (next.SetEquals(_cells))
        {
            return;
        }

        _cells = next;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (_cells.Count == 0)
        {
            return;
        }

        _time += (float)delta;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (_layout is null)
        {
            return;
        }

        var size = _layout.CellSize;
        foreach (var cell in _cells)
        {
            var ground = _layout.CellCenter(cell) + new Vector2(size.X * 0.26f, size.Y * 0.36f);
            var phase = (cell.X * 0.7f) + (cell.Y * 1.3f); // neighbouring sacks don't bob in step
            if (SackTexture is null)
            {
                DrawFallback(ground - new Vector2(0, size.Y * 0.1f), Mathf.Min(size.X, size.Y) * 0.14f);
                continue;
            }

            var bob = Mathf.Round(Mathf.Sin((_time * 2.6f) + phase) * BobHeight);
            var tex = SackTexture.GetSize();
            DrawSetTransform(ground, 0f, new Vector2(1f, 0.35f));
            DrawCircle(Vector2.Zero, tex.X * 0.42f, new Color(0f, 0f, 0f, 0.3f));
            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
            var topLeft = ground + new Vector2(-tex.X / 2f, -tex.Y + 2f + bob);
            DrawTexture(SackTexture, topLeft.Round());
            DrawGlint(topLeft + new Vector2(tex.X * 0.45f, tex.Y * 0.1f), (_time + phase) % GlintPeriod);
        }
    }

    /// <summary>A four-point star that flashes for a moment at the start of each period.</summary>
    private void DrawGlint(Vector2 at, float t)
    {
        const float flash = 0.35f;
        if (t > flash)
        {
            return;
        }

        var k = Mathf.Sin(t / flash * Mathf.Pi);
        var arm = 2f + (5f * k);
        var color = GlintColor with { A = k };
        DrawLine(at - new Vector2(arm, 0), at + new Vector2(arm, 0), color, 1.5f);
        DrawLine(at - new Vector2(0, arm), at + new Vector2(0, arm), color, 1.5f);
        DrawCircle(at, 1.5f * k + 0.5f, color);
    }

    private void DrawFallback(Vector2 center, float radius)
    {
        DrawCircle(center, radius + 1.5f, OutlineColor);
        DrawCircle(center, radius, SackColor);
        DrawLine(center + new Vector2(-radius * 0.6f, -radius), center + new Vector2(radius * 0.6f, -radius), OutlineColor, 2f);
    }
}
