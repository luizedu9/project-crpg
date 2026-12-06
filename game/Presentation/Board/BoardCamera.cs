using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>Board camera (PROJECT_SPEC §5): pan with WASD, middle-mouse drag or screen edges; zoom with the wheel.</summary>
public partial class BoardCamera : Camera2D
{
    /// <summary>Keyboard / edge pan speed in screen pixels per second.</summary>
    [Export] public float PanSpeed { get; set; } = 900f;

    /// <summary>Zoom change per wheel notch.</summary>
    [Export] public float ZoomStep { get; set; } = 0.1f;

    /// <summary>Smallest zoom (furthest out).</summary>
    [Export] public float MinZoom { get; set; } = 0.5f;

    /// <summary>Largest zoom (closest in).</summary>
    [Export] public float MaxZoom { get; set; } = 2f;

    /// <summary>Screen-edge pan band in pixels; 0 disables edge panning.</summary>
    [Export] public float EdgePanMargin { get; set; }

    /// <summary>How fast the camera catches up with a followed node (fraction of the gap closed per second, ~1/s²).</summary>
    [Export] public float FollowSharpness { get; set; } = 6f;

    /// <summary>The node the camera follows (exploration: the leader), or null. Panning by hand stops following.</summary>
    public Node2D? Following { get; private set; }

    /// <summary>Follows <paramref name="target"/> smoothly until the player pans; null stops following.</summary>
    public void Follow(Node2D? target)
    {
        Following = target;
        _once = false;
    }

    /// <summary>
    /// Glides smoothly to <paramref name="target"/> once and stays there (a portrait click): it doesn't keep following;
    /// panning by hand stops it.
    /// </summary>
    public void CenterOn(Node2D target)
    {
        Following = target;
        _once = true;
    }

    private bool _once;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        var direction = KeyboardDirection() + EdgeDirection();
        if (direction != Vector2.Zero)
        {
            Following = null;
            Position += direction.Normalized() * PanSpeed * (float)delta / Zoom.X;
        }
        else if (Following is { } target && IsInstanceValid(target))
        {
            var weight = 1f - Mathf.Exp(-FollowSharpness * (float)delta);
            Position = Position.Lerp(target.GlobalPosition, weight);
            if (_once && Position.DistanceTo(target.GlobalPosition) < 2f)
            {
                Following = null; // centered: a one-time glide ends here
                _once = false;
            }
        }
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }:
                SetZoomLevel(Zoom.X + ZoomStep);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }:
                SetZoomLevel(Zoom.X - ZoomStep);
                break;
            case InputEventMouseMotion motion when motion.ButtonMask.HasFlag(MouseButtonMask.Middle):
                Following = null;
                Position -= motion.Relative / Zoom.X;
                break;
            default:
                return;
        }

        GetViewport().SetInputAsHandled();
    }

    private void SetZoomLevel(float level)
    {
        var clamped = Mathf.Clamp(level, MinZoom, MaxZoom);
        Zoom = new Vector2(clamped, clamped);
    }

    private Vector2 KeyboardDirection()
    {
        var direction = Vector2.Zero;
        if (GetViewport().GuiGetFocusOwner() is LineEdit)
        {
            return direction; // typing in a text field (the cheat console) doesn't pan
        }

        if (Godot.Input.IsKeyPressed(Key.W)) direction.Y -= 1;
        if (Godot.Input.IsKeyPressed(Key.S)) direction.Y += 1;
        if (Godot.Input.IsKeyPressed(Key.A)) direction.X -= 1;
        if (Godot.Input.IsKeyPressed(Key.D)) direction.X += 1;
        return direction;
    }

    private Vector2 EdgeDirection()
    {
        if (EdgePanMargin <= 0)
        {
            return Vector2.Zero;
        }

        var mouse = GetViewport().GetMousePosition();
        var size = GetViewportRect().Size;
        var direction = Vector2.Zero;
        if (mouse.X < EdgePanMargin) direction.X -= 1;
        if (mouse.X > size.X - EdgePanMargin) direction.X += 1;
        if (mouse.Y < EdgePanMargin) direction.Y -= 1;
        if (mouse.Y > size.Y - EdgePanMargin) direction.Y += 1;
        return direction;
    }
}
