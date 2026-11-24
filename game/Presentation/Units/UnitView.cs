using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>One unit on the board (spec §7.6): a swappable visual plus a health bar. Holds a view, never game state.</summary>
public partial class UnitView : Node2D
{
    private IUnitVisual? _visual;
    private int _maxHp;
    private ChargedMarker? _charged;
    private WetMarker? _wet;

    /// <summary>Scene whose root implements <see cref="IUnitVisual"/> (v1: <c>ShapeUnitVisual.tscn</c>).</summary>
    [Export] public PackedScene VisualScene { get; set; } = null!;

    /// <summary>The unit's health bar.</summary>
    [Export] public HealthBar HealthBar { get; set; } = null!;

    /// <summary>Pixels between the top of the visual and the center of the health bar.</summary>
    [Export] public float HealthBarGap { get; set; } = 6f;

    /// <summary>The unit this view shows.</summary>
    public UnitId Id { get; private set; }

    /// <summary>The visual; available after <see cref="Setup"/>.</summary>
    public IUnitVisual Visual => _visual ?? throw new InvalidOperationException("UnitView.Setup has not been called.");

    /// <summary>
    /// Instantiates the visual (<paramref name="visualScene"/>, or <see cref="VisualScene"/> when null) and places the view
    /// at <paramref name="worldPosition"/>.
    /// </summary>
    public void Setup(UnitId id, Faction faction, string name, int hp, int maxHp, Vector2 worldPosition, PackedScene? visualScene = null)
    {
        Id = id;
        Name = id.Value;
        GlobalPosition = worldPosition;
        var scene = visualScene ?? VisualScene;
        var node = scene.Instantiate();
        _visual = node as IUnitVisual
            ?? throw new InvalidOperationException($"'{scene.ResourcePath}' root does not implement IUnitVisual.");
        AddChild(node);
        _visual.Initialize(new UnitVisualSetup(this, faction, Initials(name)));
        HealthBar.Position = new Vector2(HealthBar.Position.X, -(_visual.TopOffset + HealthBarGap));
        _maxHp = maxHp;
        SetHealth(hp);
    }

    /// <summary>Updates the health bar.</summary>
    public void SetHealth(int hp) => HealthBar.SetHealth(hp, _maxHp);

    /// <summary>Shows or hides the Charged mark under the unit (MAGIC_SPEC §7.23).</summary>
    public void SetCharged(bool charged)
    {
        if (charged && _charged is null)
        {
            _charged = new ChargedMarker { ZIndex = -1 };
            AddChild(_charged);
        }

        if (_charged is not null)
        {
            _charged.Visible = charged;
        }
    }

    /// <summary>Shows or hides the Wet mark under the unit (MAGIC_SPEC §7.29).</summary>
    public void SetWet(bool wet)
    {
        if (wet && _wet is null)
        {
            _wet = new WetMarker { ZIndex = -1 };
            AddChild(_wet);
        }

        if (_wet is not null)
        {
            _wet.Visible = wet;
        }
    }

    private static string Initials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => char.ToUpperInvariant(word[0])));
}
