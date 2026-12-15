using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>
/// Sprite-animated visual (PROJECT_SPEC §6 v2, Rulebook §10) with up to 8 facings. Animations are <c>idle</c>, <c>walk</c>, <c>attack</c>,
/// <c>hit</c>, <c>death</c>, each either per direction (<c>walk_south_east</c>, from the sprite builder) or undirected
/// (drawn facing east). A missing direction uses its mirror flipped, then the east/undirected one flipped.
/// <see cref="PlayAbilityAsync"/> completes on the attack's impact frame so effects and reactions land on the blow.
/// </summary>
public partial class SpriteUnitVisual : Node2D, IUnitVisual
{
    private static readonly string[] Required = ["idle", "walk", "attack", "hit", "death"];
    private const string Idle = "idle", Walk = "walk", Attack = "attack", Hit = "hit", Death = "death", Cast = "cast";

    private Node2D _body = null!;
    private UnitVisualState _state;
    private string _facing = "east";
    private string _base = Idle;
    private Godot.Collections.Dictionary _hands = new();
    private string[] _weaponBehind = [];
    private bool _crouched;
    private bool _downed;
    private Vector2 _standingPosition;

    /// <summary>The animated sprite.</summary>
    [Export] public AnimatedSprite2D Sprite { get; set; } = null!;

    /// <summary>The equipped weapon's own sprite, shown only during a weapon attack (weapon art is not baked into the sheet).</summary>
    [Export] public Sprite2D Weapon { get; set; } = null!;

    /// <summary>Weapon position when facing east and the SpriteFrames has no <c>hands</c> entry (mirrored for west).</summary>
    [Export] public Vector2 WeaponOffset { get; set; } = new(12, -2);

    /// <summary>Where the hand holds the weapon image, from the image's center (weapons are drawn upright, grip low).</summary>
    [Export] public Vector2 WeaponGrip { get; set; } = new(0, 10);

    /// <summary>Radians the weapon swings during an attack.</summary>
    [Export] public float WeaponSwing { get; set; } = 1.1f;

    /// <summary>Attack frame where the blow lands; overridden by the SpriteFrames' <c>impact_frame</c> metadata.</summary>
    [Export] public int ImpactFrame { get; set; } = 1;

    /// <summary>Seconds per walked cell.</summary>
    [Export] public float StepSeconds { get; set; } = 0.16f;

    /// <summary>Seconds per cell of a forced slide (push).</summary>
    [Export] public float SlideStepSeconds { get; set; } = 0.08f;

    /// <summary>Crouched (stealth): the sprite's height, squashed toward its feet.</summary>
    [Export] public float CrouchHeight { get; set; } = 0.75f;

    /// <summary>Crouched: the sprite's width (a little wider, low and braced).</summary>
    [Export] public float CrouchWidth { get; set; } = 1.08f;

    /// <summary>Step time multiplier while crouched (each step is a slow creep).</summary>
    [Export] public float CrouchStepFactor { get; set; } = 1.5f;

    /// <summary>Walk-cycle speed while crouched.</summary>
    [Export] public float CrouchWalkSpeed { get; set; } = 0.6f;

    /// <summary>Opacity while crouched.</summary>
    [Export] public float CrouchAlpha { get; set; } = 0.7f;

    /// <summary>Seconds to crouch or stand up.</summary>
    [Export] public float CrouchSeconds { get; set; } = 0.15f;

    /// <summary>Pixels of the dodge on a miss.</summary>
    [Export] public float MissDistance { get; set; } = 10f;

    /// <summary>Seconds of the dodge on a miss.</summary>
    [Export] public float MissSeconds { get; set; } = 0.18f;

    /// <summary>Seconds of the fade after the death animation.</summary>
    [Export] public float DeathFadeSeconds { get; set; } = 0.3f;

    /// <summary>Opacity of a Downed hero lying on its cell (Rulebook §3.3).</summary>
    [Export] public float DownedAlpha { get; set; } = 0.7f;

    /// <summary>Color flashed on a critical hit.</summary>
    [Export] public Color CriticalFlash { get; set; } = new(1f, 0.835f, 0.063f);

    /// <summary>Ring drawn at the feet during the unit's turn.</summary>
    [Export] public Color ActiveRingColor { get; set; } = new("e6d55a");

    /// <summary>Ring radius.</summary>
    [Export] public float RingRadius { get; set; } = 24f;

    /// <summary>
    /// Heat looks (PROJECT_SPEC §6): three SpriteFrames — Ice, Warm, Fire — with the same animations as
    /// <see cref="Sprite"/>'s, swapped as the unit's Heat changes (<see cref="HeatStage"/>); empty = one look.
    /// </summary>
    [Export] public Godot.Collections.Array<SpriteFrames> HeatFrames { get; set; } = [];

    /// <inheritdoc />
    public float TopOffset { get; private set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        var frames = Sprite.SpriteFrames;
        foreach (var animation in Required.Where(a => !HasAnimation(a)))
        {
            throw new InvalidOperationException($"'{SceneFilePath}' SpriteFrames lacks the '{animation}' animation.");
        }

        ImpactFrame = frames.HasMeta("impact_frame") ? frames.GetMeta("impact_frame").AsInt32() : ImpactFrame;
        _hands = frames.HasMeta("hands") ? frames.GetMeta("hands").AsGodotDictionary() : new();
        _weaponBehind = frames.HasMeta("weapon_behind") ? frames.GetMeta("weapon_behind").AsStringArray() : [];
        TopOffset = MeasureTop();
        _standingPosition = Sprite.Position;
        Sprite.AnimationFinished += () =>
        {
            if (_base == Death)
            {
                return;
            }

            if (_downed)
            {
                LieDown(); // a hit on a Downed hero ends lying down again
            }
            else
            {
                Play(Idle);
            }
        };
        Play(Idle);
    }

    /// <inheritdoc />
    public void Initialize(UnitVisualSetup setup)
    {
        _body = setup.Body;
        _facing = setup.Faction == Faction.Player ? "east" : "west";
        Play(Idle);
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
    public async Task PlayMoveAsync(IReadOnlyList<Vector2> worldPath)
    {
        Play(Walk);
        Sprite.SpeedScale = _crouched ? CrouchWalkSpeed : 1f;
        var stepSeconds = _crouched ? StepSeconds * CrouchStepFactor : StepSeconds;
        var tween = CreateTween();
        for (var i = 1; i < worldPath.Count; i++)
        {
            var step = worldPath[i] - worldPath[i - 1];
            tween.TweenCallback(Callable.From(() => SetFacing(step)));
            tween.TweenProperty(_body, "global_position", worldPath[i], stepSeconds);
        }

        await ToSignal(tween, Tween.SignalName.Finished);
        Sprite.SpeedScale = 1f;
        Play(Idle);
    }

    /// <inheritdoc />
    public async Task PlayAbilityAsync(AbilityMotion motion, Vector2 targetWorld, bool withWeapon)
    {
        SetFacing(targetWorld - _body.GlobalPosition);
        Play(MotionAnimation(motion));
        var animation = Sprite.Animation;
        if (withWeapon && Weapon.Texture is not null)
        {
            var sign = FacingDirection.FacesWest(_facing) ? -1f : 1f;
            Weapon.Rotation = 0f;
            Weapon.Visible = true;
            var swing = CreateTween();
            swing.TweenProperty(Weapon, "rotation", -WeaponSwing * sign, 0.08);
            swing.TweenProperty(Weapon, "rotation", WeaponSwing * sign, 0.12);
            swing.TweenProperty(Weapon, "rotation", 0f, 0.15);
            swing.TweenCallback(Callable.From(() => Weapon.Visible = false));
        }

        while (Sprite.Animation == animation && Sprite.IsPlaying() && Sprite.Frame < ImpactFrame)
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
        var side = FacingDirection.FacesWest(_facing) ? MissDistance : -MissDistance;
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
        if (!_downed)
        {
            await PlayOnceAsync(Death);
        }

        _downed = false;
        var tween = CreateTween();
        tween.TweenProperty(_body, "modulate:a", 0f, DeathFadeSeconds);
        await ToSignal(tween, Tween.SignalName.Finished);
        _body.Visible = false;
    }

    /// <inheritdoc />
    public async Task PlayDownedAsync()
    {
        _state = UnitVisualState.Idle;
        QueueRedraw();
        _downed = true;
        await PlayOnceAsync(Death);
        LieDown();
    }

    /// <inheritdoc />
    public void ShowLying()
    {
        _state = UnitVisualState.Idle;
        QueueRedraw();
        _downed = true;
        LieDown();
    }

    /// <inheritdoc />
    public Task PlayGetUpAsync()
    {
        _downed = false;
        _body.Visible = true;
        _body.Modulate = _body.Modulate with { A = 1f };
        Sprite.Modulate = Sprite.Modulate with { A = _crouched ? CrouchAlpha : 1f };
        Play(Idle);
        return Task.CompletedTask;
    }

    /// <summary>Holds the death animation's last frame, dimmed: a Downed hero lying on its cell.</summary>
    private void LieDown()
    {
        Play(Death);
        var last = Sprite.SpriteFrames.GetFrameCount(Sprite.Animation) - 1;
        Sprite.SetFrameAndProgress(last, 1f);
        Sprite.Modulate = Sprite.Modulate with { A = DownedAlpha };
    }

    /// <inheritdoc />
    public void SetFacing(Vector2 direction)
    {
        if (direction.LengthSquared() < 0.01f)
        {
            return;
        }

        var facing = FacingDirection.FromVector(direction);
        if (facing != _facing)
        {
            _facing = facing;
            Play(_base, keepProgress: true);
        }
    }

    /// <inheritdoc />
    public void SetWeapon(Texture2D? weaponSprite)
    {
        Weapon.Texture = weaponSprite;
        Weapon.Visible = false;
        PlaceWeapon(Resolve(_base));
    }

    /// <inheritdoc />
    public void SetHeat(HeatStage stage)
    {
        if (HeatFrames.Count != 3 || HeatFrames[(int)stage] is not { } frames || frames == Sprite.SpriteFrames)
        {
            return;
        }

        var (animation, frame, progress, playing) = (Sprite.Animation, Sprite.Frame, Sprite.FrameProgress, Sprite.IsPlaying());
        Sprite.SpriteFrames = frames;
        Sprite.Animation = animation;
        if (playing)
        {
            Sprite.Play(animation);
        }

        Sprite.SetFrameAndProgress(frame, progress);
    }

    /// <inheritdoc />
    public void SetCrouched(bool crouched)
    {
        if (crouched == _crouched)
        {
            return;
        }

        _crouched = crouched;
        var scale = crouched ? new Vector2(CrouchWidth, CrouchHeight) : Vector2.One;
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(Sprite, "scale", scale, CrouchSeconds);
        tween.TweenProperty(Sprite, "position", _standingPosition + new Vector2(0f, (1f - scale.Y) * FeetY()), CrouchSeconds);
        tween.TweenProperty(Sprite, "modulate:a", crouched ? CrouchAlpha : 1f, CrouchSeconds);
    }

    /// <inheritdoc />
    public void SetState(UnitVisualState state)
    {
        _state = state;
        ApplyModulate();
        QueueRedraw();
    }

    private void ApplyModulate() =>
        Sprite.SelfModulate = _state == UnitVisualState.Dimmed ? new Color(0.5f, 0.5f, 0.5f) : Colors.White;

    /// <inheritdoc />
    public override void _Draw()
    {
        if (_state is UnitVisualState.ActiveTurn or UnitVisualState.Selected)
        {
            DrawArc(Vector2.Zero, RingRadius, 0, Mathf.Tau, 48, ActiveRingColor, 3f, antialiased: true);
        }
    }

    /// <summary>Plays <paramref name="baseName"/> in the current facing; optionally keeps the frame (turning mid-walk).</summary>
    private void Play(string baseName, bool keepProgress = false)
    {
        var resolved = Resolve(baseName);
        var (frame, progress) = (Sprite.Frame, Sprite.FrameProgress);
        Sprite.FlipH = resolved.Flip;
        Sprite.Play(resolved.Name);
        if (keepProgress && baseName == _base && frame < Sprite.SpriteFrames.GetFrameCount(resolved.Name))
        {
            Sprite.SetFrameAndProgress(frame, progress);
        }

        _base = baseName;
        PlaceWeapon(resolved);
    }

    /// <summary>The animation to play for the current facing, whether to flip it, and which facing its art was drawn for.</summary>
    private (string Name, bool Flip, string Source) Resolve(string baseName)
    {
        var mirror = FacingDirection.Mirror(_facing);
        if (HasAnimationName($"{baseName}_{_facing}"))
        {
            return ($"{baseName}_{_facing}", false, _facing);
        }

        if (mirror != _facing && HasAnimationName($"{baseName}_{mirror}"))
        {
            return ($"{baseName}_{mirror}", true, mirror);
        }

        var west = FacingDirection.FacesWest(_facing);
        if (HasAnimationName(baseName))
        {
            return (baseName, west, "east");
        }

        var fallback = HasAnimationName($"{baseName}_east") ? "east"
            : FacingDirection.All.First(d => HasAnimationName($"{baseName}_{d}"));
        return ($"{baseName}_{fallback}", west && fallback == "east", fallback);
    }

    /// <summary>Puts the weapon at the hand for the drawn facing (mirrored when flipped), behind the body when facing away.</summary>
    private void PlaceWeapon((string Name, bool Flip, string Source) resolved)
    {
        Vector2 hand = _hands.TryGetValue(resolved.Source, out var point)
            ? Sprite.Position + point.AsVector2() - WeaponGrip
            : WeaponOffset;
        Weapon.Position = resolved.Flip ? new Vector2(-hand.X, hand.Y) : hand;
        Weapon.FlipH = FacingDirection.FacesWest(_facing);
        MoveChild(Weapon, _weaponBehind.Contains(_facing) ? 0 : GetChildCount() - 1);
    }

    /// <summary>The animation for <paramref name="motion"/>: its own if the sheet has it, else <c>cast</c>, else <c>attack</c>.</summary>
    private string MotionAnimation(AbilityMotion motion)
    {
        var name = motion switch
        {
            AbilityMotion.Cast => Cast,
            AbilityMotion.Raise => "raise",
            AbilityMotion.Sweep => "sweep",
            _ => Attack,
        };
        return HasAnimation(name) ? name : motion != AbilityMotion.Strike && HasAnimation(Cast) ? Cast : Attack;
    }

    private bool HasAnimation(string baseName) =>
        HasAnimationName(baseName) || FacingDirection.All.Any(d => HasAnimationName($"{baseName}_{d}"));

    private bool HasAnimationName(string name) => Sprite.SpriteFrames.HasAnimation(name);

    /// <summary>The first idle frame's lowest opaque pixel, in the sprite's own (unscaled) space: crouching keeps it in place.</summary>
    private float FeetY()
    {
        var frame = Sprite.SpriteFrames.GetFrameTexture(Resolve(Idle).Name, 0);
        var used = frame.GetImage()?.GetUsedRect() ?? new Rect2I(Vector2I.Zero, (Vector2I)frame.GetSize());
        return (Sprite.Centered ? -frame.GetHeight() / 2f : 0f) + Sprite.Offset.Y + used.End.Y;
    }

    /// <summary>Distance from the origin to the highest opaque pixel of the first idle frame.</summary>
    private float MeasureTop()
    {
        var frame = Sprite.SpriteFrames.GetFrameTexture(Resolve(Idle).Name, 0);
        var used = frame.GetImage()?.GetUsedRect() ?? new Rect2I(Vector2I.Zero, (Vector2I)frame.GetSize());
        var frameTop = Sprite.Position.Y + (Sprite.Centered ? -frame.GetHeight() / 2f : 0f) + Sprite.Offset.Y;
        return -(frameTop + used.Position.Y);
    }

    private async Task PlayOnceAsync(string baseName)
    {
        Play(baseName);
        await ToSignal(Sprite, AnimatedSprite2D.SignalName.AnimationFinished);
    }
}
