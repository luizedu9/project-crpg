using Crpg.Core.Abilities;
using Crpg.Core.Units;
using Crpg.Game.Presentation.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The unit sheet (PROJECT_SPEC §5): everything about one unit in one column, in a window in the middle of the screen,
/// opened by right-clicking the unit on the board or its portrait (<see cref="Hud.InspectUnit"/>). Top to bottom: the
/// header (portrait; the name in its faction's colour, Defense and the reaction; level and XP), HP · Mana · Stride and
/// each magic pool, the conditions as chips, the attributes, the resistances and vulnerabilities (only when it has
/// any), the equipment as the inventory's slots (read-only; only when it wears something), then the abilities and spells
/// as icons. Everything carries its tooltip. ✕, Esc or a right-click on empty ground closes it.
/// </summary>
/// <remarks>
/// The sheet refreshes after every presented action (and while exploring, every world tick): each section is rebuilt
/// only when what it shows changed, so the control under the mouse is not freed (the board would take the hover).
/// </remarks>
public partial class UnitPanel : PanelContainer
{
    private const int SheetWidth = 320;
    private const int PortraitSize = 64;
    private const int AbilityIconSize = 36;
    private const int AbilityColumns = 7;
    private static readonly Color PlayerColor = new("5aa2ff");
    private static readonly Color EnemyColor = new("e0584f");
    private static readonly Color NeutralColor = new("b8b8b8");
    private static readonly Color HarmfulChip = new("b5443c");
    private static readonly Color HelpfulChip = new("3f8f4e");
    private static readonly Color NeutralChip = new("3f6fb0");
    private static readonly Color DimColor = new(1f, 1f, 1f, 0.6f);
    private TextureRect _portrait = null!;
    private Label _name = null!;
    private StatIconRow _defense = null!;
    private TextureRect _reaction = null!;
    private Label _level = null!;
    private ProgressBar _xp = null!;
    private StatIconRow _vitals = null!;
    private HFlowContainer _conditions = null!;
    private StatIconRow _attributes = null!;
    private StatIconRow _resistances = null!;
    private VBoxContainer _equipment = null!;
    private VBoxContainer _abilities = null!;
    private string? _conditionsKey;
    private string? _equipmentKey;
    private string? _abilitiesKey;
    private Texture2D? _reactionReady;
    private Texture2D? _reactionSpent;
    private AbilityId _unarmedId;
    private Texture2D? _unarmedIcon;
    private IReadOnlyDictionary<string, Texture2D?> _abilityIcons = new Dictionary<string, Texture2D?>();
    private Func<string?, Texture2D?> _itemSprite = _ => null;

    /// <summary>The unit shown, while open.</summary>
    public UnitId? Shown { get; private set; }

    /// <summary>The column every section is created in.</summary>
    [Export] public VBoxContainer Content { get; set; } = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop; // clicks on the sheet never reach the board
        Content.CustomMinimumSize = new Vector2(SheetWidth, 0);
        _reactionReady = GD.Load<Texture2D>("res://assets/placeholder/ui/reaction_ready.png");
        _reactionSpent = GD.Load<Texture2D>("res://assets/placeholder/ui/reaction_spent.png");
        Content.AddChild(BuildHeader());
        _vitals = new StatIconRow();
        _conditions = new HFlowContainer { MouseFilter = MouseFilterEnum.Ignore };
        _conditions.AddThemeConstantOverride("h_separation", 4);
        _conditions.AddThemeConstantOverride("v_separation", 4);
        _attributes = new StatIconRow();
        _resistances = new StatIconRow();
        _equipment = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _abilities = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var section in new Control[] { _vitals, _conditions, _attributes, _resistances, _equipment, _abilities })
        {
            Content.AddChild(section);
        }
    }

    /// <summary>
    /// The icons the sheet needs: <paramref name="unarmedId"/> and <paramref name="unarmedIcon"/> for the fist,
    /// <paramref name="abilityIcons"/> by ability id (and weapon key), <paramref name="itemSprite"/> by item id.
    /// </summary>
    public void Initialize(
        AbilityId unarmedId,
        Texture2D? unarmedIcon,
        IReadOnlyDictionary<string, Texture2D?> abilityIcons,
        Func<string?, Texture2D?> itemSprite)
    {
        _unarmedId = unarmedId;
        _unarmedIcon = unarmedIcon;
        _abilityIcons = abilityIcons ?? throw new ArgumentNullException(nameof(abilityIcons));
        _itemSprite = itemSprite ?? throw new ArgumentNullException(nameof(itemSprite));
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

    /// <summary>Opens (or refreshes) the sheet on <paramref name="unit"/> in the middle of the screen.</summary>
    public void ShowUnit(Unit unit, Texture2D? portrait)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (Shown != unit.Id)
        {
            _conditionsKey = _equipmentKey = _abilitiesKey = null; // another unit: rebuild everything
        }

        Shown = unit.Id;
        ShowHeader(unit, portrait);
        _vitals.ShowVitals(unit);
        ShowConditions(unit);
        _attributes.ShowAttributes(unit);
        _resistances.ShowResistances(unit);
        ShowEquipment(unit);
        ShowAbilities(unit);

        if (!Visible)
        {
            MoveToFront(); // over the other HUD panels; only on opening, not on each refresh under the mouse
        }

        Visible = true;
        Fit();
        Callable.From(Fit).CallDeferred(); // again once the rows have laid out (the condition chips wrap)
    }

    /// <summary>Shrinks the sheet to its contents and centres it on the screen.</summary>
    private void Fit()
    {
        ResetSize();
        Position = ((GetViewportRect().Size - Size) / 2).Floor();
    }

    /// <summary>Hides the sheet.</summary>
    public void Close()
    {
        Visible = false;
        Shown = null;
    }

    private HBoxContainer BuildHeader()
    {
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
        header.AddChild(_portrait);

        var lines = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        lines.AddThemeConstantOverride("separation", 2);
        var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        top.AddThemeConstantOverride("separation", 10);
        _name = new Label { VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Stop };
        _name.AddThemeFontSizeOverride("font_size", 22);
        _defense = new StatIconRow();
        _reaction = new TextureRect
        {
            CustomMinimumSize = new Vector2(18, 18),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Stop,
        };
        top.AddChild(_name);
        top.AddChild(_defense);
        top.AddChild(_reaction);
        lines.AddChild(top);

        _level = new Label { MouseFilter = MouseFilterEnum.Ignore, Modulate = DimColor };
        lines.AddChild(_level);
        _xp = new ProgressBar
        {
            CustomMinimumSize = new Vector2(0, 6),
            ShowPercentage = false,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        lines.AddChild(_xp);
        header.AddChild(lines);

        var close = new Button { Text = "✕", FocusMode = FocusModeEnum.None, SizeFlagsVertical = SizeFlags.ShrinkBegin };
        close.Pressed += Close;
        header.AddChild(close);
        return header;
    }

    /// <summary>
    /// Portrait; name in the faction's colour (the faction in its tooltip), Defense, reaction; a hero's level and XP
    /// with a bar toward the next level, an enemy's XP reward, and a Downed or Unconscious state.
    /// </summary>
    private void ShowHeader(Unit unit, Texture2D? portrait)
    {
        _portrait.Texture = portrait;
        _portrait.Visible = portrait is not null;
        _name.Text = unit.Definition.Name;
        _name.TooltipText = unit.Faction.ToString();
        _name.AddThemeColorOverride("font_color", unit.Faction switch
        {
            Faction.Player => PlayerColor,
            Faction.Enemy => EnemyColor,
            _ => NeutralColor,
        });
        _defense.ShowDefense(unit);
        _reaction.Texture = unit.HasReaction ? _reactionReady : _reactionSpent;
        _reaction.TooltipText = unit.HasReaction ? "Reaction ready" : "Reaction spent until its next turn";

        var experience = Crpg.Game.UI.TooltipText.ForExperience(unit).TrimStart('\n');
        var downed = Crpg.Game.UI.TooltipText.ForDowned(unit).TrimStart(' ', '·').Trim();
        _level.Text = string.Join(" · ", new[] { experience, downed }.Where(t => t.Length > 0));
        _level.Visible = _level.Text.Length > 0;
        var hero = unit.IsHero && !unit.Definition.NeverActs;
        _xp.Visible = hero && unit.XpForNextLevel is not null;
        if (_xp.Visible)
        {
            _xp.MaxValue = unit.XpForNextLevel!.Value;
            _xp.Value = unit.Xp;
        }
    }

    /// <summary>One chip per condition: name, stacks and time left, tinted harmful / helpful / neither.</summary>
    private void ShowConditions(Unit unit)
    {
        var key = string.Join(";", unit.Conditions.Select(c => $"{c.Definition.Id}:{c.Stacks}:{c.TurnsLeft}"));
        if (key == _conditionsKey)
        {
            return;
        }

        _conditionsKey = key;
        Clear(_conditions);
        foreach (var condition in unit.Conditions)
        {
            var id = condition.Definition.Id;
            var chip = new PanelContainer
            {
                MouseFilter = MouseFilterEnum.Stop,
                TooltipText = $"{condition.Definition.Name} ({Crpg.Game.UI.TooltipText.ForDuration(condition)})\n" +
                    condition.Definition.Description,
            };
            var style = new StyleBoxFlat
            {
                BgColor = ConditionBadges.IsHelpful(id) ? HelpfulChip
                    : ConditionBadges.IsNeutral(id) ? NeutralChip
                    : HarmfulChip,
            };
            style.SetCornerRadiusAll(3);
            style.SetContentMarginAll(3);
            style.ContentMarginLeft = style.ContentMarginRight = 6;
            chip.AddThemeStyleboxOverride("panel", style);
            var turns = condition.Definition.UntilCombatEnds ? "" : $" {Math.Max(condition.TurnsLeft, 1)}";
            var stacks = condition.Stacks > 1 || condition.Definition.Stacks ? $" ×{condition.Stacks}" : ""; // ×1 too
            chip.AddChild(new Label { Text = $"{condition.Definition.Name}{stacks}{turns}", MouseFilter = MouseFilterEnum.Ignore });
            _conditions.AddChild(chip);
        }

        _conditions.Visible = unit.Conditions.Count > 0;
    }

    /// <summary>The inventory's equipment slots, read-only; hidden when the unit wears and holds nothing.</summary>
    private void ShowEquipment(Unit unit)
    {
        var equipped = unit.Inventory.Equipment;
        var key = string.Join(";", equipped.OrderBy(e => e.Key).Select(e => $"{e.Key}:{e.Value.Id}:{e.Value.Quantity}"));
        if (key == _equipmentKey)
        {
            return;
        }

        _equipmentKey = key;
        Clear(_equipment);
        if (equipped.Count > 0)
        {
            _equipment.AddChild(new HSeparator());
            _equipment.AddChild(EquipmentView.Build(unit.Inventory, id => _itemSprite(id), "Equipment"));
        }

        _equipment.Visible = equipped.Count > 0;
    }

    /// <summary>Every ability as its icon: weapon, unarmed and innate abilities first, then the spells known.</summary>
    private void ShowAbilities(Unit unit)
    {
        var own = unit.Abilities.Where(a => !a.IsSpell && !a.IsAid).DistinctBy(a => a.Id).ToList();
        var spells = unit.KnownSpells.DistinctBy(a => a.Id).ToList();
        var key = $"{unit.EquippedWeapon?.Id}|{string.Join(";", own.Select(a => a.Id.Value))}|" +
            string.Join(";", spells.Select(a => a.Id.Value));
        if (key == _abilitiesKey)
        {
            return;
        }

        _abilitiesKey = key;
        Clear(_abilities);
        if (own.Count + spells.Count == 0)
        {
            _abilities.Visible = false;
            return;
        }

        _abilities.Visible = true;
        _abilities.AddChild(new HSeparator());
        AddIconGroup(unit, "Abilities", own);
        AddIconGroup(unit, "Spells", spells);
    }

    private void AddIconGroup(Unit unit, string title, IReadOnlyList<AbilityDefinition> abilities)
    {
        if (abilities.Count == 0)
        {
            return;
        }

        var label = new Label { Text = title, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 16);
        _abilities.AddChild(label);
        // a grid, not a flow: its height is known before layout, so the sheet is sized to hold every row
        var icons = new GridContainer { Columns = AbilityColumns, MouseFilter = MouseFilterEnum.Ignore };
        icons.AddThemeConstantOverride("h_separation", 4);
        icons.AddThemeConstantOverride("v_separation", 4);
        foreach (var ability in abilities)
        {
            icons.AddChild(AbilityTile(unit, ability));
        }

        _abilities.AddChild(icons);
    }

    /// <summary>The ability's icon (its initials on a dark square when it has none), with its description as tooltip.</summary>
    private Control AbilityTile(Unit unit, AbilityDefinition ability)
    {
        var tooltip = Crpg.Game.UI.TooltipText.ForAbility(ability);
        var icon = AbilityIcon.For(unit, ability, _unarmedId, _unarmedIcon, _abilityIcons, _itemSprite);
        if (icon is not null)
        {
            return new TextureRect
            {
                Texture = icon,
                CustomMinimumSize = new Vector2(AbilityIconSize, AbilityIconSize),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = TextureFilterEnum.Nearest,
                MouseFilter = MouseFilterEnum.Stop,
                TooltipText = tooltip,
            };
        }

        var square = new ColorRect
        {
            Color = new Color(0.18f, 0.2f, 0.26f),
            CustomMinimumSize = new Vector2(AbilityIconSize, AbilityIconSize),
            MouseFilter = MouseFilterEnum.Stop,
            TooltipText = tooltip,
        };
        var initials = new Label
        {
            Text = string.Concat(ability.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => w[0])),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        initials.SetAnchorsPreset(LayoutPreset.FullRect);
        square.AddChild(initials);
        return square;
    }

    private static void Clear(Node container)
    {
        foreach (var child in container.GetChildren())
        {
            container.RemoveChild(child); // out now: a queued-only child would still count toward the size this frame
            child.QueueFree();
        }
    }
}
