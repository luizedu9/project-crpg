using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The reaction question (spec §3.9): a small panel below the screen center with the reaction's icon, who may react,
/// what happened, and two buttons — take the reaction (with its icon) or "Don't react". Code-only; <see cref="Hud"/> creates it. Click only, like the action bar.
/// </summary>
public partial class ReactionPrompt : PanelContainer
{
    private const float BelowCenter = 150f;
    private const int PictureSize = 64;
    private const int ButtonIconSize = 28;
    private TextureRect _picture = null!;
    private Label _title = null!;
    private Label _trigger = null!;
    private Button _use = null!;
    private TaskCompletionSource<bool>? _answer;

    /// <summary>Builds the hidden prompt.</summary>
    public static ReactionPrompt Create()
    {
        var prompt = new ReactionPrompt { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        var layout = new HBoxContainer();
        layout.AddThemeConstantOverride("separation", 12);
        prompt._picture = new TextureRect
        {
            CustomMinimumSize = new Vector2(PictureSize, PictureSize),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        prompt._title = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        prompt._title.AddThemeFontSizeOverride("font_size", 18);
        prompt._trigger = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 12);
        prompt._use = new Button
        {
            FocusMode = FocusModeEnum.None,
            ExpandIcon = true,
            TextureFilter = TextureFilterEnum.Nearest,
        };
        prompt._use.AddThemeConstantOverride("icon_max_width", ButtonIconSize);
        var decline = new Button { Text = "Don't react", FocusMode = FocusModeEnum.None };
        prompt._use.Pressed += () => prompt.Answer(true);
        decline.Pressed += () => prompt.Answer(false);
        buttons.AddChild(prompt._use);
        buttons.AddChild(decline);
        box.AddChild(prompt._title);
        box.AddChild(prompt._trigger);
        box.AddChild(buttons);
        layout.AddChild(prompt._picture);
        layout.AddChild(box);
        prompt.AddChild(layout);
        return prompt;
    }

    /// <summary>True while waiting for an answer.</summary>
    public bool IsAsking => _answer is not null;

    /// <summary>
    /// Shows the question with the reaction's <paramref name="icon"/> (none: no picture) and completes with true (react)
    /// or false (don't react) on a click.
    /// </summary>
    public Task<bool> AskAsync(string title, string trigger, string useLabel, Texture2D? icon = null)
    {
        _picture.Texture = icon;
        _picture.Visible = icon is not null;
        _use.Icon = icon;
        _title.Text = title;
        _trigger.Text = trigger;
        _use.Text = useLabel;
        _answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Visible = true;
        ResetSize();
        var screen = GetViewportRect().Size;
        Position = ((screen - Size) / 2) + new Vector2(0, BelowCenter);
        return _answer.Task;
    }

    private void Answer(bool use)
    {
        Visible = false;
        var answer = _answer;
        _answer = null;
        answer?.TrySetResult(use);
    }
}
