using Godot;

namespace Crpg.Game.UI;

/// <summary>Full-screen victory/defeat overlay with a Restart button; blocks board input while shown.</summary>
public partial class EndScreen : Control
{
    /// <summary>The player pressed Restart.</summary>
    [Signal] public delegate void RestartRequestedEventHandler();

    /// <summary>"Victory!" / "Defeat".</summary>
    [Export] public Label TitleLabel { get; set; } = null!;

    /// <summary>Round summary.</summary>
    [Export] public Label DetailLabel { get; set; } = null!;

    /// <summary>The Restart button.</summary>
    [Export] public Button RestartButton { get; set; } = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        Visible = false;
        RestartButton.Pressed += () => EmitSignal(SignalName.RestartRequested);
    }

    /// <summary>Shows the result of the battle.</summary>
    public void ShowResult(bool victory, int round)
    {
        TitleLabel.Text = victory ? "Victory!" : "Defeat";
        DetailLabel.Text = victory
            ? $"The enemies fell in round {round}."
            : $"Your party fell in round {round}.";
        Visible = true;
        RestartButton.GrabFocus();
    }
}
