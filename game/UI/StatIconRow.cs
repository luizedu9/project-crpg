using Crpg.Core.Abilities;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// A row of icon + number pairs for a unit: its HP, Stride and pools; its Defense; its four attributes; or its
/// Resistances and Vulnerabilities (Rulebook §2.3). Icons are in <c>assets/placeholder/ui/</c>: <c>stat_*.png</c>,
/// <c>move.png</c>, the pool icons, <c>attr_*.png</c>, <c>resist_*.png</c> and <c>vuln_*.png</c> (one each per damage
/// type). Used by
/// <see cref="UnitPanel"/>. Each icon + number pair takes the mouse for its tooltip (what it is; an attribute also what it
/// does); the row itself ignores it.
/// </summary>
public partial class StatIconRow : HBoxContainer
{
    private const int IconSize = 28;
    private const string IconFolder = "res://assets/placeholder/ui/";
    private static readonly Color VulnerabilityColor = new(1f, 0.384f, 0.384f);
    private int _used; // pairs filled by the current Show… call

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 10);
    }

    /// <summary>
    /// HP (<c>stat_hp</c>, <c>hp/max</c>), Mana (when it has any), Stride (<c>move</c>), then each magic pool it has
    /// (Rulebook §9.2): Kinetic, Heat, Catalyst, Solvent, Precipitate, as <c>value/max</c>.
    /// </summary>
    public void ShowVitals(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        _used = 0;
        Add("stat_hp", $"{unit.Hp}/{unit.MaxHp}", null, Crpg.Game.UI.TooltipText.ForHealthIcon(unit));
        if (unit.Mana.Max > 0)
        {
            Add("mana", Of(unit.Mana), null, Crpg.Game.UI.TooltipText.ForManaIcon(unit.Mana));
        }

        Add("move", unit.Stride.ToString(), null, Crpg.Game.UI.TooltipText.ForStrideIcon(unit));
        if (unit.HasPool(PoolKind.Kinetic))
        {
            Add("kinetic", Of(unit.Kinetic), null, Crpg.Game.UI.TooltipText.ForKineticIcon(unit.Kinetic));
        }

        if (unit.HasPool(PoolKind.Heat))
        {
            Add("thermal_hot", Of(unit.Heat), null, Crpg.Game.UI.TooltipText.ForHeat(unit.Heat));
        }

        foreach (var kind in new[] { PoolKind.Catalyst, PoolKind.Solvent, PoolKind.Precipitate }.Where(unit.HasPool))
        {
            var pool = unit.Pool(kind);
            Add(kind.ToString().ToLowerInvariant(), Of(pool), null,
                Crpg.Game.UI.TooltipText.ForComponent(kind.ToString(), pool));
        }

        HideUnused();
        Visible = true;
    }

    /// <summary>Current Defense (<c>stat_defense</c>, Rulebook §2.2: one value, melee or ranged).</summary>
    public void ShowDefense(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        _used = 0;
        Add("stat_defense", unit.CurrentDefense().ToString(), null, Crpg.Game.UI.TooltipText.ForDefenseIcon(unit));
        HideUnused();
        Visible = true;
    }

    private static string Of(ResourcePool pool) => $"{pool.Value}/{pool.Max}";

    /// <summary>Might, Finesse, Intellect and Resilience, each as its icon and value.</summary>
    public void ShowAttributes(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        _used = 0;
        var a = unit.Attributes;
        Add("attr_might", a.Might.ToString(), null, Crpg.Game.UI.TooltipText.ForAttributeIcon("Might", a.Might));
        Add("attr_finesse", a.Finesse.ToString(), null, Crpg.Game.UI.TooltipText.ForAttributeIcon("Finesse", a.Finesse));
        Add("attr_intellect", a.Intellect.ToString(), null, Crpg.Game.UI.TooltipText.ForAttributeIcon("Intellect", a.Intellect));
        Add("attr_resilience", a.Resilience.ToString(), null, Crpg.Game.UI.TooltipText.ForAttributeIcon("Resilience", a.Resilience));
        HideUnused();
        Visible = true;
    }

    /// <summary>
    /// Each damage type the unit resists (its steel shield icon and the amount taken off) or is vulnerable to (its
    /// cracked red shield and the amount added, in red), resistances first; hidden when it has none.
    /// </summary>
    public void ShowResistances(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        _used = 0;
        foreach (var (type, value) in Enum.GetValues<DamageType>().Select(t => (Type: t, Value: unit.Resistance(t)))
                     .Where(r => r.Value != 0).OrderBy(r => r.Value < 0).ThenBy(r => r.Type))
        {
            Add(ResistanceIcon(type, value), Math.Abs(value).ToString(), value < 0 ? VulnerabilityColor : null,
                Crpg.Game.UI.TooltipText.ForResistanceIcon(type, value));
        }

        HideUnused();
        Visible = _used > 0;
    }

    /// <summary>
    /// The icon file (without folder and extension) for <paramref name="value"/> of <paramref name="type"/>:
    /// <c>resist_physical</c> for a Resistance (positive), <c>vuln_chemical</c> for a Vulnerability (negative).
    /// </summary>
    public static string ResistanceIcon(DamageType type, int value) =>
        $"{(value < 0 ? "vuln" : "resist")}_{type.ToString().ToLowerInvariant()}";

    /// <summary>Hides the pairs a refresh didn't use (a unit with fewer resistances than the last one shown).</summary>
    private void HideUnused()
    {
        for (var i = _used; i < GetChildCount(); i++)
        {
            GetChild<Control>(i).Visible = false;
        }
    }

    /// <summary>
    /// The next icon and its value; hovering the pair shows <paramref name="tooltip"/> (what it is and does). A pair
    /// from the last refresh is updated in place, never freed and rebuilt: the sheet refreshes after every presented
    /// action (and while exploring, every world tick), and freeing the pair under the mouse would leave Godot with no
    /// hovered control, so the board behind the sheet would take the hover ("Walk N cells").
    /// </summary>
    private void Add(string icon, string value, Color? color, string tooltip)
    {
        if (_used == GetChildCount())
        {
            var created = new HBoxContainer { MouseFilter = MouseFilterEnum.Stop };
            created.AddThemeConstantOverride("separation", 3);
            created.AddChild(new TextureRect
            {
                CustomMinimumSize = new Vector2(IconSize, IconSize),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = TextureFilterEnum.Nearest,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                MouseFilter = MouseFilterEnum.Ignore,
            });
            created.AddChild(new Label { VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore });
            AddChild(created);
        }

        var pair = GetChild<HBoxContainer>(_used++);
        pair.Visible = true;
        pair.TooltipText = tooltip;
        pair.GetChild<TextureRect>(0).Texture = GD.Load<Texture2D>($"{IconFolder}{icon}.png");
        var label = pair.GetChild<Label>(1);
        label.Text = value;
        if (color is { } c)
        {
            label.AddThemeColorOverride("font_color", c);
        }
        else
        {
            label.RemoveThemeColorOverride("font_color");
        }
    }
}
