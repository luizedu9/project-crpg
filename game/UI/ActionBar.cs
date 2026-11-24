using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Bottom bar (spec §4, MAGIC_SPEC §9): the active unit's status as icons (weapon in hand, then action, move, mana,
/// kinetic and thermal stacked in two rows), ability buttons grouped Weapon | Kinetic | Thermal
/// (click only), the unit's reactions (toggles: on = asked, off = declined without asking), the inventory (a bag; I) and End Turn (an hourglass; Space is its only shortcut). Empty groups are hidden; the whole bar is hidden
/// outside the player's turn.
/// </summary>
public partial class ActionBar : PanelContainer
{
    private const int ButtonSize = 52;
    private const int IconSize = 40;
    private const int WeaponIconSize = 64;
    private const int StatIconSize = 28;
    private static readonly Color ReactionOffTint = new(1f, 0.45f, 0.45f, 0.55f);
    private static readonly Color ReactionIdleTint = new(1f, 1f, 1f, 0.55f);

    private const float PopupGap = 6f;

    private readonly Dictionary<int, Button> _buttons = [];
    private Button _reactionsButton = null!;
    private PanelContainer _reactionPopup = null!;
    private VBoxContainer _reactionList = null!;
    private bool _reactionsOpen;

    /// <summary>An ability button was pressed; <paramref name="index"/> is the ability's position in the unit's abilities.</summary>
    [Signal] public delegate void AbilitySelectedEventHandler(int index);

    /// <summary>The inventory (bag) button was pressed; same as the I key.</summary>
    [Signal] public delegate void InventoryPressedEventHandler();

    /// <summary>A reaction toggle was clicked; <paramref name="key"/> is its <see cref="ReactionIcon.Key"/>.</summary>
    [Signal] public delegate void ReactionToggledEventHandler(string key);

    /// <summary>The End Turn button was pressed.</summary>
    [Signal] public delegate void EndTurnPressedEventHandler();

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

    /// <summary>Action available (green ball).</summary>
    [Export] public Texture2D? ActionReadyIcon { get; set; }

    /// <summary>No action left (black ball).</summary>
    [Export] public Texture2D? ActionSpentIcon { get; set; }

    /// <summary>Bonus action available (orange triangle).</summary>
    [Export] public Texture2D? BonusReadyIcon { get; set; }

    /// <summary>No bonus action left (black triangle).</summary>
    [Export] public Texture2D? BonusSpentIcon { get; set; }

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

    /// <summary>Thermal below 0 (thermometer with ice).</summary>
    [Export] public Texture2D? ThermalColdIcon { get; set; }

    /// <summary>Thermal at 0 (plain thermometer).</summary>
    [Export] public Texture2D? ThermalNeutralIcon { get; set; }

    /// <summary>Thermal above 0 (thermometer with fire).</summary>
    [Export] public Texture2D? ThermalHotIcon { get; set; }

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
        SetInteractive(false);
    }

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
        foreach (var group in groups.Where(g => g.Actions.Count > 0))
        {
            var column = new VBoxContainer();
            column.AddThemeConstantOverride("separation", 4);
            column.AddChild(new Label { Text = group.Title.ToUpperInvariant(), Modulate = new Color(1, 1, 1, 0.6f) });
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            column.AddChild(row);
            foreach (var action in group.Actions)
            {
                row.AddChild(CreateButton(action));
            }

            AbilityButtons.AddChild(column);
        }

        SetInteractive(true);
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
        var button = new Button
        {
            ToggleMode = true,
            ButtonPressed = reaction.On,
            FocusMode = FocusModeEnum.None,
            TooltipText = $"{reaction.Name} · {state} (click to switch)\n{reaction.Tooltip}",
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
    }

    /// <summary>
    /// Weapon icon (a fist when unarmed), then two stacked rows: action · bonus action · reaction · move, and mana ·
    /// kinetic · thermal.
    /// </summary>
    private void ShowStatus(TurnStatus status)
    {
        ClearChildren(Status);

        var weapon = Picture(status.WeaponIcon ?? UnarmedIcon, WeaponIconSize);
        weapon.TooltipText = status.WeaponTooltip;
        weapon.MouseFilter = MouseFilterEnum.Stop;
        Status.AddChild(weapon);

        var hasAction = status.Actions > 0;
        var hasBonus = status.BonusActions > 0;
        var thermal = status.Thermal.Value;
        var rows = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        rows.AddThemeConstantOverride("separation", 2);
        rows.AddChild(StatRow(
            Stat(hasAction ? ActionReadyIcon : ActionSpentIcon, "", hasAction ? "Action available" : "No action left"),
            Stat(
                hasBonus ? BonusReadyIcon : BonusSpentIcon,
                "",
                hasBonus
                    ? "Bonus action available (equip, unequip, use an item)"
                    : "No bonus action left"),
            Stat(
                status.HasReaction ? ReactionReadyIcon : ReactionSpentIcon,
                "",
                status.HasReaction
                    ? "Reaction available: an opportunity attack or a reaction spell (see REACTIONS)"
                    : "Reaction spent (back at the start of your next turn)"),
            Stat(MoveIcon, $"{status.MovePoints}/{status.Speed}", $"Move {status.MovePoints}/{status.Speed}")));
        rows.AddChild(StatRow(
            Stat(ManaIcon, $"{status.Mana.Value}/{status.Mana.Max}", $"Mana {status.Mana.Value}/{status.Mana.Max}"),
            Stat(KineticIcon, $"{status.Kinetic.Value}/{status.Kinetic.Max}", $"Kinetic {status.Kinetic.Value}/{status.Kinetic.Max}"),
            Stat(
                thermal < 0 ? ThermalColdIcon : thermal > 0 ? ThermalHotIcon : ThermalNeutralIcon,
                ThermalText(status.Thermal),
                Crpg.Game.UI.TooltipText.ForThermal(thermal))));
        Status.AddChild(rows);
    }

    /// <summary>Thermal against the limit on its side: <c>0/6</c>, <c>+1/6</c>, <c>-1/6</c>.</summary>
    private static string ThermalText(ResourcePool thermal) => thermal.Value switch
    {
        > 0 => $"+{thermal.Value}/{thermal.Max}",
        < 0 => $"{thermal.Value}/{-thermal.Min}",
        _ => $"0/{thermal.Max}",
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

    private Button CreateButton(ActionButton action)
    {
        var header = action.Detail.Length > 0 ? $"{action.Label} · {action.Detail}" : action.Label;
        var button = new Button
        {
            Disabled = !action.Enabled,
            ToggleMode = true,
            FocusMode = FocusModeEnum.None,
            TooltipText = $"{header}\n{action.Tooltip}",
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
        button.Pressed += () => EmitSignal(SignalName.AbilitySelected, index);
        _buttons[index] = button;
        return button;
    }
}

/// <summary>
/// The active unit's status for the action bar: the right-hand weapon's icon (null = unarmed) and its tooltip, actions
/// and bonus actions left, whether its reaction is available, move points left of <paramref name="Speed"/>, and the
/// mana, kinetic and thermal pools (from Core).
/// </summary>
public sealed record TurnStatus(
    Texture2D? WeaponIcon,
    string WeaponTooltip,
    int Actions,
    int BonusActions,
    bool HasReaction,
    int MovePoints,
    int Speed,
    ResourcePool Mana,
    ResourcePool Kinetic,
    ResourcePool Thermal);

/// <summary>A titled group of action bar buttons (Weapon, Kinetic, Thermal).</summary>
public sealed record ActionGroup(string Title, IReadOnlyList<ActionButton> Actions);

/// <summary>
/// One ability button: <paramref name="Label"/> (name), <paramref name="Detail"/> (cost or damage/range line),
/// <paramref name="Tooltip"/> (description, or why it is disabled) and the ability's index in the unit's abilities.
/// The button shows <paramref name="Icon"/> (the name when null); name and detail head its tooltip.
/// </summary>
public sealed record ActionButton(
    int AbilityIndex, string Label, string Detail, bool Enabled, string Tooltip, Texture2D? Icon = null);

/// <summary>
/// One entry of the REACTIONS column: <paramref name="Key"/> identifies it for toggling (the spell id, or
/// <c>opportunity_attack</c>), <paramref name="On"/> = the player is asked when it triggers (off = declined without
/// asking), <paramref name="Usable"/> = it could be taken now (reaction left, cost affordable), <paramref name="Tooltip"/>
/// says when it triggers and what it costs. <paramref name="Icon"/> null: the opportunity attack icon (or the name).
/// </summary>
public sealed record ReactionIcon(
    string Key, string Name, Texture2D? Icon, bool On, bool Usable, string Tooltip, bool IsOpportunityAttack = false);
