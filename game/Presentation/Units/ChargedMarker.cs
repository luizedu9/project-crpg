using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>
/// The Charged mark (MAGIC_SPEC §7.23) under a unit: a pale blue, slowly pulsing ring of crackle dashes, shown while the
/// unit is Charged. Drawn by code; added by <see cref="UnitView"/>.
/// </summary>
public partial class ChargedMarker : Node2D
{
    private float _time;

    /// <summary>Ring color.</summary>
    [Export] public Color Color { get; set; } = new("8fd8ff");

    /// <summary>Ring radius in pixels.</summary>
    [Export] public float Radius { get; set; } = 22f;

    /// <summary>Dashes around the ring.</summary>
    [Export] public int Dashes { get; set; } = 10;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        var pulse = 0.55f + (0.35f * Mathf.Sin(_time * 6f));
        var step = Mathf.Tau / Dashes;
        for (var i = 0; i < Dashes; i++)
        {
            var start = (i * step) + (_time * 1.5f);
            DrawArc(Vector2.Zero, Radius, start, start + (step * 0.5f), 4, Color with { A = pulse }, 2f, antialiased: true);
        }
    }
}
