using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>
/// Placeholder visual for a Cryo Barrier (Rulebook §12.4): one pale-blue block per covered cell, drawn around the view's
/// origin (its first cell). It turns more transparent as it warms toward its melt point and fades out when it melts or
/// breaks. Objects never walk, attack or face anywhere, so those calls do nothing. With <see cref="FadesWithHeat"/> off
/// and grey colours it is the stone objects' visual too (Stone Pillar, Stone Wall; <c>StoneObjectVisual.tscn</c>).
/// </summary>
public partial class CryoBarrierVisual : Node2D, IUnitVisual
{
    private readonly List<Vector2> _cells = [Vector2.Zero];
    private Vector2 _cellSize = new(64, 64);
    private float _cold = 1f;
    private Node2D? _body;

    /// <summary>Block fill at full cold.</summary>
    [Export] public Color IceColor { get; set; } = new("a8dcf5");

    /// <summary>Block outline.</summary>
    [Export] public Color EdgeColor { get; set; } = new("e8f7ff");

    /// <summary>Whether warming makes it fainter (ice); stone stays solid.</summary>
    [Export] public bool FadesWithHeat { get; set; } = true;

    /// <summary>Fraction of the cell the block leaves empty on each side.</summary>
    [Export] public float Inset { get; set; } = 0.06f;

    /// <summary>Seconds of the hit flash.</summary>
    [Export] public float HitSeconds { get; set; } = 0.18f;

    /// <summary>Seconds of the melt fade.</summary>
    [Export] public float DeathSeconds { get; set; } = 0.6f;

    /// <inheritdoc />
    public float TopOffset => _cellSize.Y / 2;

    /// <summary>
    /// The covered cells, as offsets from the view's origin (its first cell), and the cell size; called by the spawner
    /// right after <see cref="Initialize"/>.
    /// </summary>
    public void SetCells(IEnumerable<Vector2> offsets, Vector2 cellSize)
    {
        _cells.Clear();
        _cells.AddRange(offsets);
        _cellSize = cellSize;
        QueueRedraw();
    }

    /// <inheritdoc />
    public void Initialize(UnitVisualSetup setup)
    {
        _body = setup.Body;
        QueueRedraw();
    }

    /// <inheritdoc />
    public Task PlayMoveAsync(IReadOnlyList<Vector2> worldPath) => Task.CompletedTask;

    /// <inheritdoc />
    public Task PlaySlideAsync(IReadOnlyList<Vector2> worldPath) => Task.CompletedTask;

    /// <inheritdoc />
    public void SetTemperature(float heat)
    {
        // −1 = freshly frozen (solid), 0 = about to melt (faint).
        _cold = Mathf.Clamp(-heat, 0f, 1f);
        QueueRedraw();
    }

    /// <inheritdoc />
    public Task PlayAbilityAsync(AbilityMotion motion, Vector2 targetWorld, bool withWeapon) => Task.CompletedTask;

    /// <inheritdoc />
    public async Task PlayHitAsync(bool critical)
    {
        var tween = CreateTween();
        tween.TweenProperty(this, "modulate", Colors.White * 2f, HitSeconds / 2);
        tween.TweenProperty(this, "modulate", Colors.White, HitSeconds / 2);
        await ToSignal(tween, Tween.SignalName.Finished);
    }

    /// <inheritdoc />
    public Task PlayMissAsync() => Task.CompletedTask;

    /// <inheritdoc />
    public async Task PlayDeathAsync()
    {
        // Fade the whole unit view (blocks and health bar), like the other visuals do.
        var target = _body ?? this;
        var tween = CreateTween();
        tween.TweenProperty(target, "modulate:a", 0f, DeathSeconds);
        await ToSignal(tween, Tween.SignalName.Finished);
        target.Visible = false;
    }

    /// <inheritdoc />
    public Task PlayDownedAsync() => Task.CompletedTask; // objects never go down (Rulebook §3.3)

    /// <inheritdoc />
    public void ShowLying()
    {
    }

    /// <inheritdoc />
    public Task PlayGetUpAsync() => Task.CompletedTask;

    /// <inheritdoc />
    public void SetFacing(Vector2 direction)
    {
    }

    /// <inheritdoc />
    public void SetState(UnitVisualState state)
    {
    }

    /// <inheritdoc />
    public void SetCrouched(bool crouched)
    {
    }

    /// <inheritdoc />
    public void SetWeapon(Texture2D? weaponSprite)
    {
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        var alpha = FadesWithHeat ? 0.45f + (0.5f * _cold) : 0.95f;
        var fill = new Color(IceColor, alpha);
        var edge = new Color(EdgeColor, Mathf.Min(1f, alpha + 0.2f));
        var size = _cellSize * (1 - (2 * Inset));
        foreach (var center in _cells)
        {
            var rect = new Rect2(center - (size / 2), size);
            DrawRect(rect, fill);
            DrawRect(rect, edge, filled: false, width: 2f);
            DrawLine(rect.Position + (size * 0.2f), rect.Position + (size * new Vector2(0.45f, 0.55f)), edge, 2f);
        }
    }
}
