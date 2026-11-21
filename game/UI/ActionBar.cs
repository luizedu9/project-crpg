using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Bottom bar (spec §4, MAGIC_SPEC §9): the active unit's status, ability buttons grouped Weapon | Kinetic | Thermal
/// (click only), and End Turn (Space is its only shortcut). Empty groups are hidden.
/// </summary>
public partial class ActionBar : PanelContainer
{
    private readonly Dictionary<int, Button> _buttons = [];

    /// <summary>An ability button was pressed; <paramref name="index"/> is the ability's position in the unit's abilities.</summary>
    [Signal] public delegate void AbilitySelectedEventHandler(int index);

    /// <summary>The End Turn button was pressed.</summary>
    [Signal] public delegate void EndTurnPressedEventHandler();

    /// <summary>Container the ability groups are created in.</summary>
    [Export] public HBoxContainer AbilityButtons { get; set; } = null!;

    /// <summary>Shows the active unit's resources.</summary>
    [Export] public Label StatusLabel { get; set; } = null!;

    /// <summary>The End Turn button.</summary>
    [Export] public Button EndTurnButton { get; set; } = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        EndTurnButton.FocusMode = FocusModeEnum.None;
        AbilityButtons.AddThemeConstantOverride("separation", 20);
        EndTurnButton.Pressed += () => EmitSignal(SignalName.EndTurnPressed);
        SetInteractive(false);
    }

    /// <summary>Rebuilds the bar for a player turn: status text and one titled group of buttons per entry.</summary>
    public void ShowTurn(string status, IReadOnlyList<ActionGroup> groups)
    {
        StatusLabel.Text = status;
        foreach (var child in AbilityButtons.GetChildren())
        {
            child.QueueFree();
        }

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

    /// <summary>Highlights the selected ability button (null = none).</summary>
    public void SetSelected(int? index)
    {
        foreach (var (i, button) in _buttons)
        {
            button.SetPressedNoSignal(i == index);
        }
    }

    /// <summary>Enables or disables every control (disabled while presenting and on AI turns).</summary>
    public void SetInteractive(bool interactive)
    {
        EndTurnButton.Disabled = !interactive;
        AbilityButtons.Visible = interactive;
        if (!interactive)
        {
            StatusLabel.Text = "";
        }
    }

    private Button CreateButton(ActionButton action)
    {
        var button = new Button
        {
            Text = action.Detail.Length > 0 ? $"{action.Label}\n{action.Detail}" : action.Label,
            Disabled = !action.Enabled,
            ToggleMode = true,
            FocusMode = FocusModeEnum.None,
            TooltipText = action.Tooltip,
        };
        var index = action.AbilityIndex;
        button.Pressed += () => EmitSignal(SignalName.AbilitySelected, index);
        _buttons[index] = button;
        return button;
    }
}

/// <summary>A titled group of action bar buttons (Weapon, Kinetic, Thermal).</summary>
public sealed record ActionGroup(string Title, IReadOnlyList<ActionButton> Actions);

/// <summary>
/// One ability button: <paramref name="Label"/> (name), <paramref name="Detail"/> (cost or damage/range line),
/// <paramref name="Tooltip"/> (description, or why it is disabled) and the ability's index in the unit's abilities.
/// </summary>
public sealed record ActionButton(int AbilityIndex, string Label, string Detail, bool Enabled, string Tooltip);
