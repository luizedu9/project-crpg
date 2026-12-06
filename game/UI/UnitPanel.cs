using Crpg.Core.Abilities;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The unit sheet (PROJECT_SPEC §5): everything about one unit in a window in the middle of the screen, opened by
/// right-clicking the unit on the board or its portrait (<see cref="Hud.InspectUnit"/>). Portrait, name and faction;
/// HP, Defense and Stride icons; attribute icons; resistance and vulnerability icons; Mana, Kinetic and Heat bars (each only with its pool);
/// tokens left (acting unit), reaction; equipment, abilities and spells; conditions. ✕, Esc or a right-click on empty ground closes it.
/// </summary>
public partial class UnitPanel : PanelContainer
{
    private const int TextWidth = 440;
    private const int PortraitSize = 64;
    private static readonly Color ManaColor = new(0.45f, 0.55f, 1f);
    private static readonly Color KineticColor = new(1f, 0.85f, 0.3f);
    private static readonly Color HeatColor = new(1f, 0.4f, 0.3f);
    private static readonly Color ComponentColor = new(0.56f, 0.86f, 0.35f);
    private ResourceBar _mana = null!;
    private ResourceBar _kinetic = null!;
    private ResourceBar _heat = null!;
    private ResourceBar _catalyst = null!;
    private ResourceBar _solvent = null!;
    private ResourceBar _precipitate = null!;
    private TextureRect _portrait = null!;
    private Label _title = null!;
    private StatIconRow _vitals = null!;
    private StatIconRow _attributes = null!;
    private StatIconRow _resistances = null!;
    private Label _details = null!;

    /// <summary>The unit shown, while open.</summary>
    public UnitId? Shown { get; private set; }

    /// <summary>Container the three resource bars are created in.</summary>
    [Export] public VBoxContainer Bars { get; set; } = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop; // clicks on the sheet never reach the board
        _mana = AddBar();
        _kinetic = AddBar();
        _heat = AddBar();
        _catalyst = AddBar();
        _solvent = AddBar();
        _precipitate = AddBar();

        var column = Bars.GetParent();
        var header = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        header.AddThemeConstantOverride("separation", 10);
        _portrait = new TextureRect
        {
            CustomMinimumSize = new Vector2(PortraitSize, PortraitSize),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _title = new Label
        {
            VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _title.AddThemeFontSizeOverride("font_size", 22);
        var close = new Button { Text = "✕", FocusMode = FocusModeEnum.None, SizeFlagsVertical = SizeFlags.ShrinkBegin };
        close.Pressed += Close;
        header.AddChild(_portrait);
        header.AddChild(_title);
        header.AddChild(close);
        column.AddChild(header);
        column.MoveChild(header, 0);

        // under the header: HP / Defense / Stride, the attributes, the resistances and vulnerabilities; then the bars
        _vitals = new StatIconRow();
        _attributes = new StatIconRow();
        _resistances = new StatIconRow();
        foreach (var (row, index) in new[] { (_vitals, 1), (_attributes, 2), (_resistances, 3) })
        {
            column.AddChild(row);
            column.MoveChild(row, index);
        }

        _details = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(TextWidth, 0),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        column.AddChild(_details); // after the bars
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled(); // Esc closes the sheet only, it cancels nothing else
        }
    }

    /// <summary>
    /// Opens the sheet on <paramref name="unit"/> in the middle of the screen. Tokens and Stride points left appear only
    /// when <paramref name="isActive"/> (they are per turn); the reaction always shows (it lasts the round).
    /// </summary>
    public void ShowUnit(Unit unit, bool isActive, Texture2D? portrait)
    {
        ArgumentNullException.ThrowIfNull(unit);
        Shown = unit.Id;
        _portrait.Texture = portrait;
        _portrait.Visible = portrait is not null;
        _title.Text = $"{unit.Definition.Name}\n{unit.Faction}{Crpg.Game.UI.TooltipText.ForDowned(unit)}" +
            Crpg.Game.UI.TooltipText.ForExperience(unit);
        _vitals.ShowVitals(unit);
        _attributes.ShowAttributes(unit);
        _resistances.ShowResistances(unit);
        _mana.SetPool("Mana", unit.Mana, ManaColor);
        _mana.Visible = unit.Mana.Max > 0;
        _kinetic.SetPool("Kinetic", unit.Kinetic, KineticColor);
        _kinetic.Visible = unit.HasPool(PoolKind.Kinetic); // only with a Kinetic or Gravity spell (Rulebook §9.2)
        _heat.SetPool("Heat", unit.Heat, HeatColor);
        _heat.Visible = unit.HasPool(PoolKind.Heat); // only with a Thermal spell (Rulebook §9.2)
        foreach (var (bar, kind) in new[]
                 {
                     (_catalyst, PoolKind.Catalyst), (_solvent, PoolKind.Solvent), (_precipitate, PoolKind.Precipitate),
                 })
        {
            bar.SetPool(kind.ToString(), unit.Pool(kind), ComponentColor);
            bar.Visible = unit.HasPool(kind); // only with a Chemistry spell (Rulebook §9.2)
        }
        _details.Text = Details(unit, isActive);

        if (!Visible)
        {
            MoveToFront(); // over the other HUD panels; only on opening, not on each refresh under the mouse
        }

        Visible = true;
        ResetSize();
        Position = ((GetViewportRect().Size - Size) / 2).Floor();
    }

    /// <summary>Hides the sheet.</summary>
    public void Close()
    {
        Visible = false;
        Shown = null;
    }

    private static string Details(Unit unit, bool isActive)
    {
        var lines = new List<string>
        {
            (isActive ? $"Tokens {unit.Resources.Tokens}   Stride points {unit.Resources.MovePoints}   " : "") +
            $"Reaction {(unit.HasReaction ? "ready" : "spent")}",
        };

        var equipment = unit.Inventory.Equipment.OrderBy(e => e.Key)
            .Select(e => $"  {Crpg.Game.UI.TooltipText.ForSlot(e.Key)}: {e.Value.Item.Name}" +
                (e.Value.Quantity > 1 ? $" ×{e.Value.Quantity}" : ""))
            .ToList();
        lines.Add("");
        lines.Add("Equipment");
        lines.AddRange(equipment.Count > 0 ? equipment : ["  nothing"]);

        var abilities = Names(unit.Abilities.Where(a => a.Source is not (AbilitySource.Spell or AbilitySource.Aid)));
        if (abilities.Length > 0)
        {
            lines.Add("");
            lines.Add($"Abilities: {abilities}");
        }

        var spells = Names(unit.KnownSpells);
        if (spells.Length > 0)
        {
            lines.Add("");
            lines.Add($"Spells: {spells}");
        }

        if (unit.Conditions.Count > 0)
        {
            lines.Add("");
            lines.Add("Conditions");
            lines.Add(Crpg.Game.UI.TooltipText.ForConditions(unit));
        }

        return string.Join("\n", lines);
    }

    private static string Names(IEnumerable<AbilityDefinition> abilities) =>
        string.Join(", ", abilities.Select(a => a.Name).Distinct());

    private ResourceBar AddBar()
    {
        var bar = new ResourceBar();
        Bars.AddChild(bar);
        return bar;
    }
}
