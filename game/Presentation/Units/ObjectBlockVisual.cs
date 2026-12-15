using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>
/// Placeholder visual for a raised object (Solidify's Stone Wall; <c>StoneObjectVisual.tscn</c>, Rulebook §17): one block
/// per covered cell, drawn around the view's origin (its first cell); it fades out when it breaks. Objects never walk,
/// attack or face anywhere, so those calls do nothing.
/// </summary>
public partial class ObjectBlockVisual : Node2D, IUnitVisual
{
    private readonly List<Vector2> _cells = [Vector2.Zero];
    private Vector2 _cellSize = new(64, 64);
    private Node2D? _body;

    /// <summary>Block fill.</summary>
    [Export] public Color FillColor { get; set; } = new("888888");

    /// <summary>Block outline.</summary>
    [Export] public Color EdgeColor { get; set; } = new("444444");

    /// <summary>Fraction of the cell the block leaves empty on each side.</summary>
    [Export] public float Inset { get; set; } = 0.06f;

    /// <summary>Seconds of the hit flash.</summary>
    [Export] public float HitSeconds { get; set; } = 0.18f;

    /// <summary>Seconds of the fade when it breaks.</summary>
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
    public void SetHeat(HeatStage stage)
    {
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        var fill = new Color(FillColor, 0.95f);
        var edge = EdgeColor;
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
