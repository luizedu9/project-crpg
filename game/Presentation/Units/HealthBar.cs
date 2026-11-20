using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>Small HP bar drawn above a unit. Updated from <c>DamageDealt</c> events, never from Core state.</summary>
public partial class HealthBar : Node2D
{
    private float _fraction = 1f;

    /// <summary>Bar size in pixels, centered on the node.</summary>
    [Export] public Vector2 Size { get; set; } = new(48, 6);

    /// <summary>Background color.</summary>
    [Export] public Color BackColor { get; set; } = new("1b1e24");

    /// <summary>Fill color.</summary>
    [Export] public Color FillColor { get; set; } = new("5cb85c");

    /// <summary>Shows <paramref name="hp"/> of <paramref name="maxHp"/>.</summary>
    public void SetHealth(int hp, int maxHp)
    {
        if (maxHp <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxHp), maxHp, "Max HP must be positive.");
        }

        _fraction = Mathf.Clamp((float)hp / maxHp, 0f, 1f);
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        var topLeft = -Size / 2;
        DrawRect(new Rect2(topLeft, Size), BackColor);
        DrawRect(new Rect2(topLeft, new Vector2(Size.X * _fraction, Size.Y)), FillColor);
    }
}
