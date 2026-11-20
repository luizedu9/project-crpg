using Godot;

namespace Crpg.Game.UI;

/// <summary>Bottom bar: active unit's resources, one button per ability (hotkeys 1–9) and End Turn (spec §4).</summary>
public partial class ActionBar : PanelContainer
{
    private readonly List<Button> _buttons = [];

    /// <summary>An ability button was pressed; <paramref name="index"/> is the ability's 0-based position.</summary>
    [Signal] public delegate void AbilitySelectedEventHandler(int index);

    /// <summary>The End Turn button was pressed.</summary>
    [Signal] public delegate void EndTurnPressedEventHandler();

    /// <summary>Container the ability buttons are created in.</summary>
    [Export] public HBoxContainer AbilityButtons { get; set; } = null!;

    /// <summary>Shows the active unit's resources.</summary>
    [Export] public Label StatusLabel { get; set; } = null!;

    /// <summary>The End Turn button.</summary>
    [Export] public Button EndTurnButton { get; set; } = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        EndTurnButton.FocusMode = FocusModeEnum.None;
        EndTurnButton.Pressed += () => EmitSignal(SignalName.EndTurnPressed);
        SetInteractive(false);
    }

    /// <summary>Rebuilds the bar for a player turn: status text and one button per ability.</summary>
    public void ShowTurn(string status, IReadOnlyList<(string Label, bool Enabled)> abilities)
    {
        StatusLabel.Text = status;
        foreach (var button in _buttons)
        {
            button.QueueFree();
        }

        _buttons.Clear();
        for (var i = 0; i < abilities.Count; i++)
        {
            var index = i;
            var button = new Button
            {
                Text = $"{i + 1}  {abilities[i].Label}",
                Disabled = !abilities[i].Enabled,
                ToggleMode = true,
                FocusMode = FocusModeEnum.None,
            };
            button.Pressed += () => EmitSignal(SignalName.AbilitySelected, index);
            AbilityButtons.AddChild(button);
            _buttons.Add(button);
        }

        SetInteractive(true);
    }

    /// <summary>Highlights the selected ability button (null = none).</summary>
    public void SetSelected(int? index)
    {
        for (var i = 0; i < _buttons.Count; i++)
        {
            _buttons[i].SetPressedNoSignal(i == index);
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
}
