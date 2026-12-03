using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>v1 placeholder visual (PROJECT_SPEC §6, §7): a colored circle with initials, animated with short tweens.</summary>
public partial class ShapeUnitVisual : Node2D, IUnitVisual
{
    private Node2D _body = null!;
    private Color _color;
    private string _label = "";
    private UnitVisualState _state;
    private Texture2D? _weapon;
    private bool _showWeapon;
    private Color _tint = Colors.White;
    private bool _crouched;

    /// <summary>Circle radius in pixels.</summary>
    [Export] public float Radius { get; set; } = 24f;

    /// <summary>Fill for player units.</summary>
    [Export] public Color PlayerColor { get; set; } = new("4c9be8");

    /// <summary>Fill for enemy units.</summary>
    [Export] public Color EnemyColor { get; set; } = new("d9534f");

    /// <summary>Ring drawn while it is this unit's turn.</summary>
    [Export] public Color ActiveRingColor { get; set; } = new("f5d76e");

    /// <summary>Label font size.</summary>
    [Export] public int FontSize { get; set; } = 18;

    /// <summary>Seconds per walked cell.</summary>
    [Export] public float StepSeconds { get; set; } = 0.14f;

    /// <summary>Seconds per cell of a forced slide (push).</summary>
    [Export] public float SlideStepSeconds { get; set; } = 0.08f;

    /// <summary>Crouched (stealth): height kept, step time multiplied, alpha.</summary>
    [Export] public float CrouchHeight { get; set; } = 0.7f;

    /// <summary>Step time multiplier while crouched.</summary>
    [Export] public float CrouchStepFactor { get; set; } = 1.5f;

    /// <summary>Opacity while crouched.</summary>
    [Export] public float CrouchAlpha { get; set; } = 0.7f;

    /// <summary>Seconds to crouch or stand up.</summary>
    [Export] public float CrouchSeconds { get; set; } = 0.15f;

    /// <summary>Pixels of the attack lunge.</summary>
    [Export] public float LungeDistance { get; set; } = 18f;

    /// <summary>Seconds of each half of the attack lunge.</summary>
    [Export] public float LungeSeconds { get; set; } = 0.1f;

    /// <summary>Seconds of the hit flash.</summary>
    [Export] public float HitSeconds { get; set; } = 0.18f;

    /// <summary>Seconds of the death fade.</summary>
    [Export] public float DeathSeconds { get; set; } = 0.45f;

    /// <inheritdoc />
    public float TopOffset => Radius + 4;

    /// <inheritdoc />
    public void Initialize(UnitVisualSetup setup)
    {
        _body = setup.Body;
        _color = setup.Faction == Faction.Player ? PlayerColor : EnemyColor;
        _label = setup.Label;
        QueueRedraw();
    }

    /// <inheritdoc />
    public async Task PlayMoveAsync(IReadOnlyList<Vector2> worldPath)
    {
        var tween = CreateTween();
        foreach (var point in worldPath.Skip(1))
        {
            tween.TweenProperty(_body, "global_position", point, _crouched ? StepSeconds * CrouchStepFactor : StepSeconds);
        }

        await ToSignal(tween, Tween.SignalName.Finished);
    }

    /// <inheritdoc />
    public void SetCrouched(bool crouched)
    {
        if (crouched == _crouched)
        {
            return;
        }

        _crouched = crouched;
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(this, "scale", new Vector2(1f, crouched ? CrouchHeight : 1f), CrouchSeconds);
        tween.TweenProperty(this, "modulate:a", crouched ? CrouchAlpha : 1f, CrouchSeconds);
    }

    /// <inheritdoc />
    public async Task PlaySlideAsync(IReadOnlyList<Vector2> worldPath)
    {
        var tween = CreateTween();
        foreach (var point in worldPath.Skip(1))
        {
            tween.TweenProperty(_body, "global_position", point, SlideStepSeconds);
        }

        tween.TweenInterval(0.01);
        await ToSignal(tween, Tween.SignalName.Finished);
    }

    /// <inheritdoc />
    public void SetTemperature(float heat)
    {
        _tint = TemperatureTint.For(heat);
        QueueRedraw();
    }

    /// <inheritdoc />
    public async Task PlayAbilityAsync(AbilityMotion motion, Vector2 targetWorld, bool withWeapon)
    {
        _showWeapon = withWeapon;
        QueueRedraw();
        var offset = (targetWorld - _body.GlobalPosition).Normalized() * LungeDistance;
        var tween = CreateTween();
        tween.TweenProperty(this, "position", offset, LungeSeconds).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(this, "position", Vector2.Zero, LungeSeconds).SetTrans(Tween.TransitionType.Quad);
        await ToSignal(tween, Tween.SignalName.Finished);
        _showWeapon = false;
        QueueRedraw();
    }

    /// <inheritdoc />
    public async Task PlayHitAsync(bool critical)
    {
        var flash = critical ? new Color(1f, 0.85f, 0.2f) : Colors.White;
        var tween = CreateTween();
        tween.TweenProperty(this, "modulate", flash * 2f, HitSeconds / 2);
        tween.TweenProperty(this, "modulate", Colors.White, HitSeconds / 2);
        await ToSignal(tween, Tween.SignalName.Finished);
    }

    /// <inheritdoc />
    public async Task PlayMissAsync()
    {
        var tween = CreateTween();
        tween.TweenProperty(this, "position", new Vector2(LungeDistance / 2, 0), HitSeconds / 2);
        tween.TweenProperty(this, "position", Vector2.Zero, HitSeconds / 2);
        await ToSignal(tween, Tween.SignalName.Finished);
    }

    /// <inheritdoc />
    public async Task PlayDeathAsync()
    {
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_body, "modulate:a", 0f, DeathSeconds);
        tween.TweenProperty(this, "scale", new Vector2(0.4f, 0.4f), DeathSeconds);
        await ToSignal(tween, Tween.SignalName.Finished);
        _body.Visible = false;
    }

    /// <inheritdoc />
    public async Task PlayDownedAsync()
    {
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(this, "scale", new Vector2(1f, 0.45f), DeathSeconds); // flattened: lying down
        tween.TweenProperty(this, "modulate:a", 0.7f, DeathSeconds);
        await ToSignal(tween, Tween.SignalName.Finished);
    }

    /// <inheritdoc />
    public void ShowLying()
    {
        Scale = new Vector2(1f, 0.45f);
        Modulate = Modulate with { A = 0.7f };
    }

    /// <inheritdoc />
    public Task PlayGetUpAsync()
    {
        _body.Visible = true;
        _body.Modulate = _body.Modulate with { A = 1f };
        Modulate = Modulate with { A = 1f };
        Scale = Vector2.One;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void SetFacing(Vector2 direction)
    {
        // A circle has no facing; sprite visuals flip here.
    }

    /// <inheritdoc />
    public void SetState(UnitVisualState state)
    {
        _state = state;
        QueueRedraw();
    }

    /// <inheritdoc />
    public void SetWeapon(Texture2D? weaponSprite)
    {
        _weapon = weaponSprite;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (_weapon is not null && _showWeapon)
        {
            DrawTextureRect(_weapon, new Rect2(new Vector2(Radius * 0.4f, -Radius * 1.1f), new Vector2(Radius, Radius) * 1.2f), false);
        }

        var fill = (_state == UnitVisualState.Dimmed ? _color.Darkened(0.5f) : _color) * _tint;
        DrawCircle(Vector2.Zero, Radius, fill);
        if (_state is UnitVisualState.ActiveTurn or UnitVisualState.Selected)
        {
            DrawArc(Vector2.Zero, Radius + 4, 0, Mathf.Tau, 48, ActiveRingColor, 3f, antialiased: true);
        }

        var font = ThemeDB.FallbackFont;
        var baseline = new Vector2(-Radius, FontSize * 0.35f);
        DrawString(font, baseline, _label, HorizontalAlignment.Center, Radius * 2, FontSize, Colors.White);
    }
}
