using Crpg.Core.Battle;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The reaction question (Rulebook §6.1): a panel below the screen center listing every reaction offered at one moment —
/// what happened, then one column per hero with its reactions (icon + text) and "None" (picked by default). One choice
/// per hero; with <see cref="ReactionGroup.OneEachAbility"/> a spell picked by one hero is greyed out for the others.
/// Confirm answers. Code-only; <see cref="Hud"/> creates it. Click only, like the action bar.
/// </summary>
public partial class ReactionPrompt : PanelContainer
{
    private const float BelowCenter = 150f;
    private const int ButtonIconSize = 28;
    private const float ColumnWidth = 260f;
    private readonly List<(PendingReaction Offer, Button Button)> _options = [];
    private Label _title = null!;
    private Label _trigger = null!;
    private HBoxContainer _columns = null!;
    private ReactionGroup? _group;
    private TaskCompletionSource<IReadOnlyList<PendingReaction>>? _answer;

    /// <summary>Builds the hidden prompt.</summary>
    public static ReactionPrompt Create()
    {
        var prompt = new ReactionPrompt { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        prompt._title = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        prompt._title.AddThemeFontSizeOverride("font_size", 18);
        prompt._trigger = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        prompt._columns = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        prompt._columns.AddThemeConstantOverride("separation", 16);
        var confirm = new Button { Text = "Confirm", FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        confirm.CustomMinimumSize = new Vector2(140, 0);
        confirm.Pressed += prompt.Confirm;
        box.AddChild(prompt._title);
        box.AddChild(prompt._trigger);
        box.AddChild(new HSeparator());
        box.AddChild(prompt._columns);
        box.AddChild(new HSeparator());
        box.AddChild(confirm);
        prompt.AddChild(box);
        return prompt;
    }

    /// <summary>True while waiting for an answer.</summary>
    public bool IsAsking => _answer is not null;

    /// <summary>
    /// Shows <paramref name="group"/>: a column per reactor titled with <paramref name="nameOf"/>, an option per offer
    /// (<paramref name="labelOf"/>, <paramref name="iconOf"/>) and "None". Completes on Confirm with the offers picked
    /// (empty = nobody reacts).
    /// </summary>
    public Task<IReadOnlyList<PendingReaction>> AskAsync(
        string title,
        string trigger,
        ReactionGroup group,
        Func<UnitId, string> nameOf,
        Func<PendingReaction, string> labelOf,
        Func<PendingReaction, Texture2D?> iconOf)
    {
        ArgumentNullException.ThrowIfNull(group);
        _group = group;
        _title.Text = title;
        var hint = ReactionText.WindowHint(group.Offers[0].Trigger);
        _trigger.Text = hint.Length > 0 ? $"{trigger}\n{hint}" : trigger;
        foreach (var child in _columns.GetChildren())
        {
            child.QueueFree();
        }

        _options.Clear();
        foreach (var reactor in group.Reactors)
        {
            _columns.AddChild(BuildColumn(nameOf(reactor), group.OffersOf(reactor), labelOf, iconOf));
        }

        Refresh();
        _answer = new TaskCompletionSource<IReadOnlyList<PendingReaction>>(TaskCreationOptions.RunContinuationsAsynchronously);
        Visible = true;
        ResetSize();
        var screen = GetViewportRect().Size;
        Position = ((screen - Size) / 2) + new Vector2(0, BelowCenter);
        return _answer.Task;
    }

    private VBoxContainer BuildColumn(
        string name,
        IReadOnlyList<PendingReaction> offers,
        Func<PendingReaction, string> labelOf,
        Func<PendingReaction, Texture2D?> iconOf)
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(ColumnWidth, 0) };
        column.AddThemeConstantOverride("separation", 4);
        var header = new Label { Text = name.ToUpperInvariant(), HorizontalAlignment = HorizontalAlignment.Center };
        header.AddThemeFontSizeOverride("font_size", 16);
        column.AddChild(header);
        var radio = new ButtonGroup();
        foreach (var offer in offers)
        {
            var button = Option(labelOf(offer), iconOf(offer), radio);
            _options.Add((offer, button));
            column.AddChild(button);
        }

        var none = Option("None", null, radio);
        none.ButtonPressed = true;
        column.AddChild(none);
        return column;
    }

    private Button Option(string text, Texture2D? icon, ButtonGroup radio)
    {
        var button = new Button
        {
            Text = text,
            Icon = icon,
            ToggleMode = true,
            ButtonGroup = radio,
            FocusMode = FocusModeEnum.None,
            ExpandIcon = true,
            TextureFilter = TextureFilterEnum.Nearest,
            Alignment = HorizontalAlignment.Left,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(ColumnWidth, 0),
        };
        button.AddThemeConstantOverride("icon_max_width", ButtonIconSize);
        button.Toggled += _ => Refresh();
        return button;
    }

    /// <summary>Greys out the spells another hero already picked (each spell once).</summary>
    private void Refresh()
    {
        if (_group is not { OneEachAbility: true })
        {
            return;
        }

        var picked = Picked();
        foreach (var (offer, button) in _options)
        {
            button.Disabled = !button.ButtonPressed && picked.Any(p => p.Reactor != offer.Reactor && p.Ability == offer.Ability);
        }
    }

    private List<PendingReaction> Picked() => _options.Where(o => o.Button.ButtonPressed).Select(o => o.Offer).ToList();

    private void Confirm()
    {
        if (_answer is not { } answer)
        {
            return;
        }

        var picked = _group is { } group ? group.Offers.Where(Picked().Contains).ToList() : [];
        Visible = false;
        _answer = null;
        _group = null;
        answer.TrySetResult(picked);
    }
}
