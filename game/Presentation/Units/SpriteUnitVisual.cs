using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>
/// Sprite-animated visual (spec §5 v2, §7.4): an <see cref="AnimatedSprite2D"/> with <c>idle</c>, <c>walk</c>,
/// <c>attack</c>, <c>hit</c> and <c>death</c> animations. <see cref="PlayAbilityAsync"/> completes on the attack's impact
/// frame so effects and reactions land on the hit. Sheets face right; facing flips them.
/// </summary>
public partial class SpriteUnitVisual : Node2D, IUnitVisual
{
    private static readonly StringName Idle = "idle";
    private static readonly StringName Walk = "walk";
    private static readonly StringName Attack = "attack";
    private static readonly StringName Hit = "hit";
    private static readonly StringName Death = "death";

    private Node2D _body = null!;
    private UnitVisualState _state;

    /// <summary>The animated sprite (its SpriteFrames must have all five animations).</summary>
    [Export] public AnimatedSprite2D Sprite { get; set; } = null!;

    /// <summary>Shows the equipped weapon's own sprite (weapon art is not baked into the character sheet).</summary>
    [Export] public Sprite2D Weapon { get; set; } = null!;

    /// <summary>Hand position for the weapon when facing right (mirrored when facing left).</summary>
    [Export] public Vector2 WeaponOffset { get; set; } = new(12, -2);

    /// <summary>Radians the weapon swings during an attack.</summary>
    [Export] public float WeaponSwing { get; set; } = 1.1f;

    /// <summary>Frame of <c>attack</c> on which the blow lands.</summary>
    [Export] public int ImpactFrame { get; set; } = 1;

    /// <summary>Seconds per walked cell.</summary>
    [Export] public float StepSeconds { get; set; } = 0.16f;

    /// <summary>Pixels of the dodge on a miss.</summary>
    [Export] public float MissDistance { get; set; } = 10f;

    /// <summary>Seconds of the dodge on a miss.</summary>
    [Export] public float MissSeconds { get; set; } = 0.18f;

    /// <summary>Seconds of the fade after the death animation.</summary>
    [Export] public float DeathFadeSeconds { get; set; } = 0.3f;

    /// <summary>Color flashed on a critical hit.</summary>
    [Export] public Color CriticalFlash { get; set; } = new(1f, 0.85f, 0.2f);

    /// <summary>Ring drawn at the feet during the unit's turn.</summary>
    [Export] public Color ActiveRingColor { get; set; } = new("f5d76e");

    /// <summary>Ring radius.</summary>
    [Export] public float RingRadius { get; set; } = 24f;

    /// <inheritdoc />
    public override void _Ready()
    {
        foreach (var animation in new[] { Idle, Walk, Attack, Hit, Death })
        {
            if (!Sprite.SpriteFrames.HasAnimation(animation))
            {
                throw new InvalidOperationException($"'{SceneFilePath}' SpriteFrames lacks the '{animation}' animation.");
            }
        }

        Sprite.AnimationFinished += () =>
        {
            if (Sprite.Animation != Death)
            {
                Sprite.Play(Idle);
            }
        };
        Sprite.Play(Idle);
    }

    /// <inheritdoc />
    public void Initialize(UnitVisualSetup setup) => _body = setup.Body;

    /// <inheritdoc />
    public async Task PlayMoveAsync(IReadOnlyList<Vector2> worldPath)
    {
        Sprite.Play(Walk);
        var tween = CreateTween();
        foreach (var point in worldPath.Skip(1))
        {
            tween.TweenProperty(_body, "global_position", point, StepSeconds);
        }

        await ToSignal(tween, Tween.SignalName.Finished);
        Sprite.Play(Idle);
    }

    /// <inheritdoc />
    public async Task PlayAbilityAsync(string visualId, Vector2 targetWorld)
    {
        SetFacing(targetWorld - _body.GlobalPosition);
        Sprite.Play(Attack);
        var direction = Sprite.FlipH ? -1f : 1f;
        var swing = CreateTween();
        swing.TweenProperty(Weapon, "rotation", -WeaponSwing * direction, 0.08);
        swing.TweenProperty(Weapon, "rotation", WeaponSwing * direction, 0.12);
        swing.TweenProperty(Weapon, "rotation", 0f, 0.15);
        while (Sprite.Animation == Attack && Sprite.IsPlaying() && Sprite.Frame < ImpactFrame)
        {
            await ToSignal(Sprite, AnimatedSprite2D.SignalName.FrameChanged);
        }
    }

    /// <inheritdoc />
    public async Task PlayHitAsync(bool critical)
    {
        if (critical)
        {
            var flash = CreateTween();
            flash.TweenProperty(Sprite, "modulate", CriticalFlash * 2f, 0.08);
            flash.TweenProperty(Sprite, "modulate", Colors.White, 0.12);
        }

        await PlayOnceAsync(Hit);
    }

    /// <inheritdoc />
    public async Task PlayMissAsync()
    {
        var side = Sprite.FlipH ? MissDistance : -MissDistance;
        var tween = CreateTween();
        tween.TweenProperty(Sprite, "position:x", Sprite.Position.X + side, MissSeconds / 2);
        tween.TweenProperty(Sprite, "position:x", Sprite.Position.X, MissSeconds / 2);
        await ToSignal(tween, Tween.SignalName.Finished);
    }

    /// <inheritdoc />
    public async Task PlayDeathAsync()
    {
        _state = UnitVisualState.Idle;
        QueueRedraw();
        await PlayOnceAsync(Death);
        var tween = CreateTween();
        tween.TweenProperty(_body, "modulate:a", 0f, DeathFadeSeconds);
        await ToSignal(tween, Tween.SignalName.Finished);
        _body.Visible = false;
    }

    /// <inheritdoc />
    public void SetFacing(Vector2 direction)
    {
        if (Mathf.Abs(direction.X) > 0.01f)
        {
            Sprite.FlipH = direction.X < 0;
            Weapon.FlipH = Sprite.FlipH;
            Weapon.Position = new Vector2(Sprite.FlipH ? -WeaponOffset.X : WeaponOffset.X, WeaponOffset.Y);
        }
    }

    /// <inheritdoc />
    public void SetWeapon(Texture2D? weaponSprite)
    {
        Weapon.Texture = weaponSprite;
        Weapon.Visible = weaponSprite is not null;
        Weapon.Position = new Vector2(Sprite.FlipH ? -WeaponOffset.X : WeaponOffset.X, WeaponOffset.Y);
    }

    /// <inheritdoc />
    public void SetState(UnitVisualState state)
    {
        _state = state;
        Sprite.SelfModulate = state == UnitVisualState.Dimmed ? new Color(0.5f, 0.5f, 0.5f) : Colors.White;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (_state is UnitVisualState.ActiveTurn or UnitVisualState.Selected)
        {
            DrawArc(Vector2.Zero, RingRadius, 0, Mathf.Tau, 48, ActiveRingColor, 3f, antialiased: true);
        }
    }

    private async Task PlayOnceAsync(StringName animation)
    {
        Sprite.Play(animation);
        await ToSignal(Sprite, AnimatedSprite2D.SignalName.AnimationFinished);
    }
}
