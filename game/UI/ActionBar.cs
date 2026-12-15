using Crpg.Core.Abilities;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Bottom bar (PROJECT_SPEC §5): the active unit's status as icons (weapon in hand, then action, move, mana,
/// kinetic and Heat stacked in two rows), ability buttons grouped Weapon | Kinetic | Thermal
/// (click only), the unit's reactions (toggles: on = asked, off = declined without asking), the inventory (a bag; I) and End Turn (an hourglass; Space is its only shortcut). Empty groups are hidden; the whole bar is hidden
/// outside the player's turn.
/// </summary>
public partial class ActionBar : PanelContainer
{
    private const int ButtonSize = 52;
    private const int IconSize = 40;
    private const int WeaponIconSize = 64;
    private const int StatIconSize = 28;
    private const int CostIconSize = 20;
    private const int CostGap = 6;
    private static readonly Color ReactionOffTint = new(1f, 0.506f, 0.506f, 0.55f);
    private static readonly Color ReactionIdleTint = new(1f, 1f, 1f, 0.55f);

    private const float PopupGap = 6f;
    private const int PopupColumns = 4;
    private const int TierSlots = 3; // spells per tier (Rulebook §9.1); a reaction's slot stays empty

    private readonly Dictionary<int, Button> _buttons = [];
    private Button _reactionsButton = null!;
    private PanelContainer _reactionPopup = null!;
    private VBoxContainer _reactionList = null!;
    private bool _reactionsOpen;
    private readonly List<(string Title, Button Button, PanelContainer Popup)> _groupPopups = [];
    private string? _openGroup; // the open school popup's title, kept across rebuilds

    /// <summary>An ability button was pressed; <paramref name="index"/> is the ability's position in the unit's abilities.</summary>
    [Signal] public delegate void AbilitySelectedEventHandler(int index);

    /// <summary>The inventory (bag) button was pressed; same as the I key.</summary>
    [Signal] public delegate void InventoryPressedEventHandler();

    /// <summary>A reaction toggle was clicked; <paramref name="key"/> is its <see cref="ReactionIcon.Key"/>.</summary>
    [Signal] public delegate void ReactionToggledEventHandler(string key);

    /// <summary>The End Turn button was pressed.</summary>
    [Signal] public delegate void EndTurnPressedEventHandler();

    /// <summary>The Done button was pressed: cast the spell with the cells picked so far.</summary>
    [Signal] public delegate void DonePressedEventHandler();

    private Button _doneButton = null!;

    /// <summary>Container the ability groups are created in.</summary>
    [Export] public HBoxContainer AbilityButtons { get; set; } = null!;

    /// <summary>Container the status icons (weapon, then the stacked resources) are created in.</summary>
    [Export] public HBoxContainer Status { get; set; } = null!;

    /// <summary>Container the reactions column is created in (left of the inventory button).</summary>
    [Export] public HBoxContainer ReactionButtons { get; set; } = null!;

    /// <summary>Icon of the opportunity attack reaction (sword with "!").</summary>
    [Export] public Texture2D? OpportunityAttackIcon { get; set; }

    /// <summary>Shown in the weapon spot when nothing is in the right hand (fist).</summary>
    [Export] public Texture2D? UnarmedIcon { get; set; }

    /// <summary>An action token available (green ball).</summary>
    [Export] public Texture2D? ActionReadyIcon { get; set; }

    /// <summary>An action token spent (black ball).</summary>
    [Export] public Texture2D? ActionSpentIcon { get; set; }

    /// <summary>An action token Haste restored: only for Strides and weapon attacks (gold ball, Rulebook §10).</summary>
    [Export] public Texture2D? ActionRestoredIcon { get; set; }

    /// <summary>Catalyst (an orange crystal, Rulebook §9.8).</summary>
    [Export] public Texture2D? CatalystIcon { get; set; }

    /// <summary>Solvent (a flask of clear liquid, Rulebook §9.8).</summary>
    [Export] public Texture2D? SolventIcon { get; set; }

    /// <summary>Precipitate (a dish of white crystals, Rulebook §9.8).</summary>
    [Export] public Texture2D? PrecipitateIcon { get; set; }

    /// <summary>Reaction available (violet diamond).</summary>
    [Export] public Texture2D? ReactionReadyIcon { get; set; }

    /// <summary>Reaction spent this round (black diamond).</summary>
    [Export] public Texture2D? ReactionSpentIcon { get; set; }

    /// <summary>Movement (feet).</summary>
    [Export] public Texture2D? MoveIcon { get; set; }

    /// <summary>Mana (drop).</summary>
    [Export] public Texture2D? ManaIcon { get; set; }

    /// <summary>Kinetic (spark).</summary>
    [Export] public Texture2D? KineticIcon { get; set; }

    /// <summary>The Thermal school's button (plain thermometer).</summary>
    [Export] public Texture2D? ThermalIcon { get; set; }

    /// <summary>Heat (thermometer with fire; Rulebook §9.5).</summary>
    [Export] public Texture2D? HeatIcon { get; set; }

    /// <summary>The Electric school's button (lightning bolt).</summary>
    [Export] public Texture2D? ElectricIcon { get; set; }

    /// <summary>The Atmosphere school group's icon (water and air, Rulebook §13).</summary>
    [Export] public Texture2D? AtmosphereIcon { get; set; }

    /// <summary>The Gravity school group's icon (a purple orb with an orbit, Rulebook §11).</summary>
    [Export] public Texture2D? GravityIcon { get; set; }

    /// <summary>The Waves school group's icon (a sun and a dark crescent, Rulebook §15).</summary>
    [Export] public Texture2D? WavesIcon { get; set; }

    /// <summary>The Chemistry school group's icon (a flask, Rulebook §16).</summary>
    [Export] public Texture2D? ChemistryIcon { get; set; }

    /// <summary>The Matter school group's icon (a stone block and a water drop in a cycle, Rulebook §17).</summary>
    [Export] public Texture2D? MatterIcon { get; set; }

    /// <summary>The inventory (bag) button, before End Turn.</summary>
    [Export] public Button InventoryButton { get; set; } = null!;

    /// <summary>The End Turn button.</summary>
    [Export] public Button EndTurnButton { get; set; } = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        EndTurnButton.FocusMode = FocusModeEnum.None;
        InventoryButton.FocusMode = FocusModeEnum.None;
        InventoryButton.Pressed += () => EmitSignal(SignalName.InventoryPressed);
        AbilityButtons.AddThemeConstantOverride("separation", 20);
        EndTurnButton.Pressed += () => EmitSignal(SignalName.EndTurnPressed);
        _doneButton = new Button
        {
            Text = "Done",
            Visible = false,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(ButtonSize * 1.5f, ButtonSize),
        };
        _doneButton.Pressed += () => EmitSignal(SignalName.DonePressed);
        var row = AbilityButtons.GetParent(); // right after the spells, before the reactions
        row.AddChild(_doneButton);
        row.MoveChild(_doneButton, AbilityButtons.GetIndex() + 1);
        SetInteractive(false);
    }

    /// <summary>
    /// Shows the Done button while the player picks cells or units for a spell (hidden with <paramref name="visible"/>
    /// false); disabled with <paramref name="why"/> as its tooltip when the picks can't be cast yet.
    /// </summary>
    public void ShowDone(bool visible, bool enabled = true, string why = "")
    {
        _doneButton.Visible = visible;
        _doneButton.Disabled = !enabled;
        _doneButton.TooltipText = enabled ? "Cast with the picks so far" : why;
    }

    /// <summary>Closes the open school popup (after a cast; picking a spell closes it too).</summary>
    public void CloseSpellPopups() => SetGroupOpen(null);

    /// <summary>
    /// Rebuilds the bar for a player turn: status icons, one titled group of buttons per entry, and the unit's reactions
    /// (hidden when it has none).
    /// </summary>
    public void ShowTurn(TurnStatus status, IReadOnlyList<ActionGroup> groups, IReadOnlyList<ReactionIcon> reactions)
    {
        ArgumentNullException.ThrowIfNull(reactions);
        ShowStatus(status);
        ShowReactions(reactions, status.HasReaction);
        ClearChildren(AbilityButtons);

        _buttons.Clear();
        ClearGroupPopups();
        foreach (var group in groups.Where(g => g.Actions.Count > 0))
        {
            var column = new VBoxContainer();
            column.AddThemeConstantOverride("separation", 4);
            column.AddChild(new Label { Text = group.Title.ToUpperInvariant(), Modulate = new Color(1, 1, 1, 0.6f) });
            if (group.Icon is not null)
            {
                column.AddChild(CreateGroupPopup(group));
                AbilityButtons.AddChild(column);
                continue;
            }

            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            column.AddChild(row);
            foreach (var action in group.Actions)
            {
                row.AddChild(CreateButton(action));
            }

            AbilityButtons.AddChild(column);
        }

        SetGroupOpen(_groupPopups.Any(p => p.Title == _openGroup) ? _openGroup : null);
        SetInteractive(true);
    }

    /// <summary>
    /// A school's button (its icon, pressed while open) and its popup: a top-level panel above it with the school's
    /// spells, one row per tier (its label, then its <see cref="TierSlots"/> spells; a reaction's slot left empty), lowest
    /// tier on top; spells without a tier in a grid of up to <see cref="PopupColumns"/> per row. Works like the reactions
    /// popup.
    /// </summary>
    private Button CreateGroupPopup(ActionGroup group)
    {
        var title = group.Title;
        var usable = group.Actions.Count(a => a.Enabled);
        var button = new Button
        {
            ToggleMode = true,
            FocusMode = FocusModeEnum.None,
            Icon = group.Icon,
            Text = group.Icon is null ? title[..1] : "", // a group without an icon shows its initial
            IconAlignment = HorizontalAlignment.Center,
            ExpandIcon = true,
            TextureFilter = TextureFilterEnum.Nearest,
            CustomMinimumSize = new Vector2(ButtonSize, ButtonSize),
            TooltipText = $"{title} spells · {usable} of {group.Actions.Count} usable now\nClick to show or hide them.",
        };
        button.AddThemeConstantOverride("icon_max_width", IconSize);
        button.Toggled += open => SetGroupOpen(open ? title : null);

        var popup = new PanelContainer { TopLevel = true, Visible = false };
        popup.AddChild(group.Actions.Any(a => a.Tier > 0) ? CreateTierGrid(group.Actions) : CreatePlainGrid(group.Actions));
        AddChild(popup);
        _groupPopups.Add((title, button, popup));
        return button;
    }

    /// <summary>The school's spells by tier: a row per tier, its label first, then its spells in <see cref="TierSlots"/> columns.</summary>
    private GridContainer CreateTierGrid(IReadOnlyList<ActionButton> actions)
    {
        var grid = new GridContainer { Columns = TierSlots + 1 };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 6);
        foreach (var tier in actions.GroupBy(a => a.Tier).OrderBy(t => t.Key == 0 ? int.MaxValue : t.Key))
        {
            var rows = tier.Chunk(TierSlots).ToList();
            for (var r = 0; r < rows.Count; r++)
            {
                grid.AddChild(new Label
                {
                    Text = r == 0 ? TierName(tier.Key) : "",
                    CustomMinimumSize = new Vector2(34, ButtonSize),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    Modulate = new Color(1, 1, 1, 0.7f),
                    TooltipText = tier.Key == 0 ? "" : $"Tier {TierName(tier.Key)}",
                    MouseFilter = MouseFilterEnum.Pass,
                });
                foreach (var action in rows[r])
                {
                    grid.AddChild(CreateButton(action));
                }

                for (var empty = rows[r].Length; empty < TierSlots; empty++)
                {
                    grid.AddChild(new Control { CustomMinimumSize = new Vector2(ButtonSize, ButtonSize) });
                }
            }
        }

        return grid;
    }

    /// <summary>Buttons in a grid of up to <see cref="PopupColumns"/> per row (spells without tiers).</summary>
    private GridContainer CreatePlainGrid(IReadOnlyList<ActionButton> actions)
    {
        var grid = new GridContainer { Columns = Math.Min(PopupColumns, actions.Count) };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 6);
        foreach (var action in actions)
        {
            grid.AddChild(CreateButton(action));
        }

        return grid;
    }

    /// <summary>A tier's name (Rulebook §9.1): I–V for basic tiers 1–5, A‑I–A‑III for advanced 6–8; "—" for none.</summary>
    private static string TierName(int tier) => tier switch
    {
        >= 1 and <= 5 => new[] { "I", "II", "III", "IV", "V" }[tier - 1],
        >= 6 and <= 8 => "A‑" + new[] { "I", "II", "III" }[tier - 6],
        _ => "—",
    };

    /// <summary>
    /// Opens the school popup titled <paramref name="title"/> (null closes them all) and closes the others and the
    /// reactions popup: one popup at a time. The open one stays open across rebuilds.
    /// </summary>
    private void SetGroupOpen(string? title)
    {
        _openGroup = title;
        foreach (var (groupTitle, button, popup) in _groupPopups)
        {
            var open = groupTitle == title;
            button.SetPressedNoSignal(open);
            popup.Visible = open;
            if (open)
            {
                Callable.From(() => PlacePopup(popup, button)).CallDeferred(); // after the layout has sized it
            }
        }

        if (title is not null && IsInstanceValid(_reactionsButton) && _reactionsOpen)
        {
            SetReactionsOpen(false);
        }
    }

    /// <summary>Frees the school popups (rebuilt by every <see cref="ShowTurn"/>).</summary>
    private void ClearGroupPopups()
    {
        foreach (var (_, _, popup) in _groupPopups)
        {
            RemoveChild(popup);
            popup.QueueFree();
        }

        _groupPopups.Clear();
    }

    /// <summary>Centers <paramref name="popup"/> just above <paramref name="anchor"/>, kept inside the screen.</summary>
    private void PlacePopup(PanelContainer popup, Control anchor)
    {
        if (!IsInstanceValid(popup) || !popup.Visible)
        {
            return;
        }

        popup.ResetSize();
        var rect = anchor.GetGlobalRect();
        var size = popup.Size;
        var screen = GetViewportRect().Size;
        var x = Math.Clamp(rect.Position.X + ((rect.Size.X - size.X) / 2), 0, Math.Max(0, screen.X - size.X));
        popup.GlobalPosition = new Vector2(x, rect.Position.Y - size.Y - PopupGap);
    }

    /// <summary>
    /// The reactions button (left of the bag; the reaction diamond, dark when spent) and its popup: a vertical panel
    /// above it with one toggle per reaction. On (pressed) = the prompt asks; off (red, dim) = declined without asking.
    /// An on reaction that can't be used now (reaction spent, can't pay) is dimmed. The popup stays open across
    /// rebuilds (a toggle redraws the bar) until the button is clicked again or the bar hides.
    /// </summary>
    private void ShowReactions(IReadOnlyList<ReactionIcon> reactions, bool hasReaction)
    {
        EnsureReactionsButton();
        ClearChildren(_reactionList);

        ReactionButtons.Visible = reactions.Count > 0;
        var on = reactions.Count(r => r.On);
        _reactionsButton.Icon = hasReaction ? ReactionReadyIcon : ReactionSpentIcon;
        _reactionsButton.TooltipText =
            $"Reactions · {on} of {reactions.Count} on · {(hasReaction ? "reaction ready" : "reaction spent")}\n"
            + "Click to see them and switch each on (you are asked) or off (declined without asking).";
        foreach (var reaction in reactions)
        {
            _reactionList.AddChild(CreateReactionButton(reaction));
        }

        SetReactionsOpen(_reactionsOpen && reactions.Count > 0);
    }

    /// <summary>
    /// Detaches and frees <paramref name="parent"/>'s children now. A plain QueueFree keeps them until the frame ends, so
    /// a rebuild while visible would lay out old and new children together (the bar and the reactions popup grew for a
    /// frame and the popup was placed at that size).
    /// </summary>
    private static void ClearChildren(Node parent)
    {
        foreach (var child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>Creates the reactions button and its (top-level) popup once.</summary>
    private void EnsureReactionsButton()
    {
        if (IsInstanceValid(_reactionsButton))
        {
            return;
        }

        _reactionsButton = new Button
        {
            ToggleMode = true,
            FocusMode = FocusModeEnum.None,
            IconAlignment = HorizontalAlignment.Center,
            ExpandIcon = true,
            TextureFilter = TextureFilterEnum.Nearest,
            CustomMinimumSize = new Vector2(ButtonSize, ButtonSize),
        };
        _reactionsButton.AddThemeConstantOverride("icon_max_width", IconSize);
        _reactionsButton.Toggled += SetReactionsOpen;
        ReactionButtons.AddChild(_reactionsButton);
        _reactionPopup = new PanelContainer { TopLevel = true, Visible = false };
        _reactionList = new VBoxContainer();
        _reactionList.AddThemeConstantOverride("separation", 6);
        _reactionPopup.AddChild(_reactionList);
        AddChild(_reactionPopup);
    }

    private void SetReactionsOpen(bool open)
    {
        _reactionsOpen = open;
        _reactionsButton.SetPressedNoSignal(open);
        _reactionPopup.Visible = open;
        if (open)
        {
            SetGroupOpen(null); // one popup at a time
            Callable.From(PlaceReactionPopup).CallDeferred(); // after the layout has sized it
        }
    }

    /// <summary>Centers the popup just above the reactions button.</summary>
    private void PlaceReactionPopup()
    {
        if (!_reactionPopup.Visible)
        {
            return;
        }

        _reactionPopup.ResetSize();
        var anchor = _reactionsButton.GetGlobalRect();
        var size = _reactionPopup.Size;
        _reactionPopup.GlobalPosition = new Vector2(
            anchor.Position.X + ((anchor.Size.X - size.X) / 2), anchor.Position.Y - size.Y - PopupGap);
    }

    private Button CreateReactionButton(ReactionIcon reaction)
    {
        var state = reaction.On ? "On: you are asked when it triggers" : "Off: declined without asking";
        var body = $"{state} (click to switch)\n{reaction.Tooltip}";
        var button = new TooltipButton
        {
            ToggleMode = true,
            ButtonPressed = reaction.On,
            FocusMode = FocusModeEnum.None,
            TooltipText = $"{reaction.Name}\n{body}",
            TooltipContent = () => AbilityTooltip(reaction.Name, reaction.Cost, null, body),
            Modulate = !reaction.On ? ReactionOffTint : reaction.Usable ? Colors.White : ReactionIdleTint,
        };
        if ((reaction.Icon ?? (reaction.IsOpportunityAttack ? OpportunityAttackIcon : null)) is { } icon)
        {
            button.Icon = icon;
            button.IconAlignment = HorizontalAlignment.Center;
            button.ExpandIcon = true;
            button.TextureFilter = TextureFilterEnum.Nearest;
            button.CustomMinimumSize = new Vector2(ButtonSize, ButtonSize);
            button.AddThemeConstantOverride("icon_max_width", IconSize);
        }
        else
        {
            button.Text = reaction.Name;
            button.CustomMinimumSize = new Vector2(0, ButtonSize);
        }

        var key = reaction.Key;
        button.Pressed += () => EmitSignal(SignalName.ReactionToggled, key);
        return button;
    }

    /// <summary>Highlights the selected ability button (null = none).</summary>
    public void SetSelected(int? index)
    {
        foreach (var (i, button) in _buttons)
        {
            button.SetPressedNoSignal(i == index);
        }
    }

    /// <summary>Shows the bar only while the player can act; hidden while presenting, on AI turns and after the battle.</summary>
    public void SetInteractive(bool interactive)
    {
        EndTurnButton.Disabled = !interactive;
        InventoryButton.Disabled = !interactive;
        Visible = interactive;
        if (!interactive && IsInstanceValid(_reactionPopup))
        {
            _reactionPopup.Visible = false; // reopened by the next ShowTurn if it was open
        }

        if (!interactive)
        {
            foreach (var (_, _, popup) in _groupPopups)
            {
                popup.Visible = false; // likewise
            }
        }
    }

    /// <summary>
    /// Weapon icon (a fist when unarmed), then two stacked rows: action tokens · Stride points, and mana · kinetic ·
    /// Heat (each pool only when the unit has it). The reaction is not here (it is never spent on one's own turn): it shows on the turn-order portraits and
    /// on the reactions button.
    /// </summary>
    private void ShowStatus(TurnStatus status)
    {
        ClearChildren(Status);

        var weapon = Picture(status.WeaponIcon ?? UnarmedIcon, WeaponIconSize);
        weapon.TooltipText = status.WeaponTooltip;
        weapon.MouseFilter = MouseFilterEnum.Stop;
        Status.AddChild(weapon);

        var rows = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        rows.AddThemeConstantOverride("separation", 2);
        var tokenTip = $"Action tokens: {status.Tokens} of {status.TokensPerTurn} left this turn"
            + (status.Restored > 0 ? $"; {status.Restored} from Haste, only for Strides and weapon attacks" : "");
        var free = status.Tokens - status.Restored;
        var tokens = Enumerable.Range(0, Math.Max(status.TokensPerTurn, status.Tokens))
            .Select(i => Stat(
                i < free ? ActionReadyIcon : i < status.Tokens ? ActionRestoredIcon ?? ActionReadyIcon : ActionSpentIcon,
                "",
                tokenTip));
        rows.AddChild(StatRow([.. tokens,
            Stat(
                MoveIcon,
                $"{status.MovePoints}/{status.Stride}",
                $"Stride: {status.MovePoints} points left in this Stride action; each ◆ Stride gives {status.Stride}")]));
        rows.AddChild(StatRow(
            [Stat(ManaIcon, $"{status.Mana.Value}/{status.Mana.Max}", $"Mana {status.Mana.Value}/{status.Mana.Max}"),
            .. status.Kinetic is { } kinetic
                ? [Stat(KineticIcon, $"{kinetic.Value}/{kinetic.Max}", $"Kinetic {kinetic.Value}/{kinetic.Max}")]
                : Array.Empty<Control>(),
            .. status.Heat is { } heat
                ? [Stat(HeatIcon, $"{heat.Value}/{heat.Max}", Crpg.Game.UI.TooltipText.ForHeat(heat))]
                : Array.Empty<Control>(),
            .. (status.Components ?? []).Select(c => Stat(
                ComponentIcon(c.Name), $"{c.Pool.Value}/{c.Pool.Max}", Crpg.Game.UI.TooltipText.ForComponent(c.Name, c.Pool)))]));
        Status.AddChild(rows);
    }

    /// <summary>The icon of a Chemistry component by name (Catalyst, Solvent, Precipitate).</summary>
    private Texture2D? ComponentIcon(string name) => name.ToLowerInvariant() switch
    {
        "catalyst" => CatalystIcon,
        "solvent" => SolventIcon,
        "precipitate" => PrecipitateIcon,
        _ => null,
    };

    private static HBoxContainer StatRow(params Control[] stats)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        foreach (var stat in stats)
        {
            row.AddChild(stat);
        }

        return row;
    }

    /// <summary>An icon with an optional value beside it; the whole pair carries the tooltip.</summary>
    private static HBoxContainer Stat(Texture2D? icon, string value, string tooltip)
    {
        var stat = new HBoxContainer { TooltipText = tooltip, MouseFilter = MouseFilterEnum.Stop };
        stat.AddThemeConstantOverride("separation", 3);
        var picture = Picture(icon, StatIconSize);
        picture.MouseFilter = MouseFilterEnum.Ignore;
        stat.AddChild(picture);
        if (value.Length > 0)
        {
            stat.AddChild(new Label
            {
                Text = value,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore,
            });
        }

        return stat;
    }

    private static TextureRect Picture(Texture2D? texture, int size) => new()
    {
        Texture = texture,
        CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = TextureFilterEnum.Nearest,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
    };

    /// <summary>
    /// The standard ability tooltip: the cost line (<see cref="CostHeader"/>), then <paramref name="body"/> (description,
    /// or why it can't be used).
    /// </summary>
    private Control AbilityTooltip(string name, CostLine cost, Texture2D? ammunitionIcon, string body)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        box.AddChild(CostHeader(name, cost, ammunitionIcon));
        if (body.Length > 0)
        {
            box.AddChild(new RichTextLabel
            {
                BbcodeEnabled = true,
                FitContent = true,
                AutowrapMode = TextServer.AutowrapMode.Off,
                ScrollActive = false,
                Text = DamageMarkup.Colorize(body), // damage in its type's colour
            });
        }

        return box;
    }

    /// <summary>
    /// One line, the same for every ability: name, then the turn resource's icon (action ball, bonus triangle or
    /// reaction diamond), then the mana icon + amount, then the other resources (kinetic spark + amount, ammunition
    /// sprite + 1, or the ammunition type as text when none is loaded; the Heat paid: hot thermometer + <c>4</c>).
    /// Resources it doesn't need are left out.
    /// </summary>
    private HBoxContainer CostHeader(string name, CostLine cost, Texture2D? ammunitionIcon)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 3);
        row.AddChild(new Label { Text = name, VerticalAlignment = VerticalAlignment.Center });
        void Gap() => row.AddChild(new Control { CustomMinimumSize = new Vector2(CostGap, 0) });
        void Amount(Texture2D? icon, string value)
        {
            Gap();
            row.AddChild(Picture(icon, CostIconSize));
            row.AddChild(new Label { Text = value, VerticalAlignment = VerticalAlignment.Center });
        }

        Gap();
        if (cost.Turn == AbilityCost.Reaction)
        {
            row.AddChild(Picture(ReactionReadyIcon, CostIconSize));
        }
        else
        {
            for (var i = 0; i < cost.Tokens; i++)
            {
                row.AddChild(Picture(ActionReadyIcon, CostIconSize));
            }
        }
        if (cost.Mana > 0)
        {
            Amount(ManaIcon, $"{cost.Mana}");
        }

        if (cost.Hp > 0)
        {
            Gap();
            row.AddChild(new Label
            {
                Text = $"{cost.Hp} HP",
                VerticalAlignment = VerticalAlignment.Center,
                Modulate = new Color(1f, 0.506f, 0.506f), // casting with HP (Rulebook §9.3)
            });
        }

        if (cost.Kinetic > 0)
        {
            Amount(KineticIcon, cost.KineticAtLeast ? $"{cost.Kinetic}+" : $"{cost.Kinetic}");
        }

        foreach (var (component, count) in new[]
                 {
                     ("catalyst", cost.Catalyst), ("solvent", cost.Solvent), ("precipitate", cost.Precipitate),
                 })
        {
            if (count > 0)
            {
                if (ComponentIcon(component) is { } icon)
                {
                    Amount(icon, $"{count}");
                }
                else
                {
                    Gap();
                    row.AddChild(new Label { Text = $"{component} {count}", VerticalAlignment = VerticalAlignment.Center });
                }
            }
        }

        if (cost.Charged > 0)
        {
            Gap();
            row.AddChild(new Label { Text = $"charged {cost.Charged}", VerticalAlignment = VerticalAlignment.Center });
        }

        if (cost.Ammunition is { } ammo)
        {
            if (ammunitionIcon is null)
            {
                Gap();
                row.AddChild(new Label { Text = $"{ammo.ToString().ToLowerInvariant()} 1", VerticalAlignment = VerticalAlignment.Center });
            }
            else
            {
                Amount(ammunitionIcon, "1");
            }
        }

        if (cost.Heat != 0)
        {
            Amount(HeatIcon, $"{cost.Heat}");
        }

        return row;
    }

    private Button CreateButton(ActionButton action)
    {
        var button = new TooltipButton
        {
            Disabled = !action.Enabled,
            ToggleMode = true,
            FocusMode = FocusModeEnum.None,
            TooltipText = $"{action.Label}\n{action.Tooltip}",
            TooltipContent = () => AbilityTooltip(action.Label, action.Cost, action.AmmunitionIcon, action.Tooltip),
        };
        if (action.Icon is { } icon)
        {
            button.Icon = icon;
            button.IconAlignment = HorizontalAlignment.Center;
            button.ExpandIcon = true;
            button.TextureFilter = TextureFilterEnum.Nearest;
            button.CustomMinimumSize = new Vector2(ButtonSize, ButtonSize);
            button.AddThemeConstantOverride("icon_max_width", IconSize);
        }
        else
        {
            button.Text = action.Label;
            button.CustomMinimumSize = new Vector2(0, ButtonSize);
        }

        var index = action.AbilityIndex;
        button.Pressed += () =>
        {
            SetGroupOpen(null); // a spell picked from a school popup closes it
            EmitSignal(SignalName.AbilitySelected, index);
        };
        _buttons[index] = button;
        return button;
    }
}

/// <summary>
/// The active unit's status for the action bar: the right-hand weapon's icon (null = unarmed) and its tooltip, action
/// tokens left of <paramref name="TokensPerTurn"/>, whether its reaction is available, the current Stride action's points
/// left of <paramref name="Stride"/> (one token's worth), and the mana, kinetic and Heat pools (from Core);
/// <paramref name="Kinetic"/> and <paramref name="Heat"/> are null for a unit without that pool (Rulebook §9.2), and so are
/// the three <paramref name="Components"/> (Catalyst, Solvent, Precipitate; Rulebook §9.8). <paramref name="Restored"/> of
/// the tokens came from Haste (Strides and weapon attacks only, Rulebook §10).
/// </summary>
public sealed record TurnStatus(
    Texture2D? WeaponIcon,
    string WeaponTooltip,
    int Tokens,
    int TokensPerTurn,
    bool HasReaction,
    int MovePoints,
    int Stride,
    ResourcePool Mana,
    ResourcePool? Kinetic,
    ResourcePool? Heat,
    IReadOnlyList<ComponentStatus>? Components = null,
    int Restored = 0);

/// <summary>One Chemistry component for the status: its name, a two-letter label (<c>Ca</c>) and its pool.</summary>
public sealed record ComponentStatus(string Name, string Short, ResourcePool Pool);

/// <summary>
/// A titled group of action bar buttons (Weapon, Kinetic, Thermal). With an <paramref name="Icon"/> (the schools) the
/// group is one button with that icon opening a popup of its spells; without one (Weapon) its buttons sit in the bar.
/// </summary>
public sealed record ActionGroup(string Title, IReadOnlyList<ActionButton> Actions, Texture2D? Icon = null);

/// <summary>
/// One ability button: <paramref name="Label"/> (name), <paramref name="Cost"/> (what using it takes),
/// <paramref name="Tooltip"/> (description, or why it is disabled) and the ability's index in the unit's abilities.
/// The button shows <paramref name="Icon"/> (the name when null); its tooltip starts with the cost line (name, then the
/// cost icons; <paramref name="AmmunitionIcon"/> = the loaded ammunition's sprite). <paramref name="Tier"/> places a
/// spell in its school popup's tier row (Rulebook §9.1; 0 = none).
/// </summary>
public sealed record ActionButton(
    int AbilityIndex,
    string Label,
    CostLine Cost,
    bool Enabled,
    string Tooltip,
    Texture2D? Icon = null,
    Texture2D? AmmunitionIcon = null,
    int Tier = 0);

/// <summary>
/// One entry of the REACTIONS column: <paramref name="Key"/> identifies it for toggling (the spell id, or
/// <c>opportunity_attack</c>), <paramref name="On"/> = the player is asked when it triggers (off = declined without
/// asking), <paramref name="Usable"/> = it could be taken now (reaction left, cost affordable), <paramref name="Tooltip"/>
/// says when it triggers; <paramref name="Cost"/> heads it as the cost line. <paramref name="Icon"/> null: the
/// opportunity attack icon (or the name).
/// </summary>
public sealed record ReactionIcon(
    string Key,
    string Name,
    CostLine Cost,
    Texture2D? Icon,
    bool On,
    bool Usable,
    string Tooltip,
    bool IsOpportunityAttack = false);
