using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>
/// The Wet mark (Flow, MAGIC_SPEC §7.29) under a unit: a deep blue ring with drops that slowly fall around it, shown
/// while the unit is Wet. Drawn by code; added by <see cref="UnitView"/>.
/// </summary>
public partial class WetMarker : Node2D
{
    private float _time;

    /// <summary>Ring and drop color.</summary>
    [Export] public Color Color { get; set; } = new("3f7fe0");

    /// <summary>Ring radius in pixels.</summary>
    [Export] public float Radius { get; set; } = 18f;

    /// <summary>Drops around the ring.</summary>
    [Export] public int Drops { get; set; } = 4;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        DrawArc(Vector2.Zero, Radius, 0f, Mathf.Tau, 24, Color with { A = 0.6f }, 2f, antialiased: true);
        for (var i = 0; i < Drops; i++)
        {
            var fall = ((_time * 0.8f) + ((float)i / Drops)) % 1f;
            var angle = (Mathf.Tau * i / Drops) + 0.4f;
            var at = new Vector2(Mathf.Cos(angle) * Radius, (Mathf.Sin(angle) * Radius * 0.5f) - 6f + (fall * 10f));
            DrawCircle(at, 2.5f, Color with { A = 1f - fall });
        }
    }
}
