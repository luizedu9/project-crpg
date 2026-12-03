using Crpg.Core.Battle;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The after-victory loot window (Rulebook §8.6, §18): every drop still on the field, one row each (icon, item, quantity,
/// who dropped it) with a Take button; Take all; a recipient picker (the living heroes, the leader first). Built in code;
/// shown by <see cref="ShowDrops"/>, closed with Close or L. Asks only: the exploration controller sends the commands.
/// </summary>
public partial class LootPanel : PanelContainer
{
    private const int IconSize = 28;
    private const int RowWidth = 520;
    private Label _title = null!;
    private OptionButton _recipient = null!;
    private VBoxContainer _rows = null!;
    private ScrollContainer _scroll = null!;
    private Button _takeAll = null!;
    private IReadOnlyList<UnitId> _heroes = [];
    private IReadOnlyList<int> _shown = [];

    /// <summary>The player chose to give the drop <paramref name="drop"/> to <paramref name="hero"/> (a unit id).</summary>
    public event Action<int, UnitId>? CollectRequested;

    /// <summary>The player chose to give every drop shown to <paramref name="hero"/>.</summary>
    public event Action<IReadOnlyList<int>, UnitId>? CollectAllRequested;

    /// <summary>True while shown.</summary>
    public bool IsOpen => Visible;

    /// <summary>A hidden panel with its controls.</summary>
    public static LootPanel Create()
    {
        var panel = new LootPanel { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 14);
        }

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        var header = new HBoxContainer();
        panel._title = new Label { Text = "Loot", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        panel._title.AddThemeFontSizeOverride("font_size", 20);
        var close = new Button { Text = "Close (L)", FocusMode = FocusModeEnum.None };
        close.Pressed += panel.Close;
        header.AddChild(panel._title);
        header.AddChild(close);
        var recipientRow = new HBoxContainer();
        recipientRow.AddChild(new Label { Text = "Give to:" });
        panel._recipient = new OptionButton { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(180, 0) };
        recipientRow.AddChild(panel._recipient);
        panel._rows = new VBoxContainer { CustomMinimumSize = new Vector2(RowWidth, 0) };
        panel._rows.AddThemeConstantOverride("separation", 4);
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(RowWidth + 16, 0),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        scroll.AddChild(panel._rows);
        panel._takeAll = new Button { Text = "Take all", FocusMode = FocusModeEnum.None };
        panel._takeAll.Pressed += () => panel.CollectAllRequested?.Invoke(panel._shown, panel.Recipient);
        var hint = new Label
        {
            Text = "Drops stay on the ground until taken; L reopens this window while exploring.",
            Modulate = new Color(1f, 1f, 1f, 0.6f),
        };
        column.AddChild(header);
        column.AddChild(recipientRow);
        column.AddChild(new HSeparator());
        column.AddChild(scroll);
        column.AddChild(panel._takeAll);
        column.AddChild(hint);
        margin.AddChild(column);
        panel.AddChild(margin);
        panel._scroll = scroll;
        return panel;
    }

    /// <summary>The hero chosen in the picker.</summary>
    private UnitId Recipient => _heroes[Math.Clamp(_recipient.Selected, 0, _heroes.Count - 1)];

    /// <summary>
    /// Shows <paramref name="state"/>'s drops for the living heroes (<paramref name="leader"/> picked first unless the
    /// player already picked another one still alive); <paramref name="spriteFor"/> gives each item's icon. Closes when
    /// nothing is left.
    /// </summary>
    public void ShowDrops(IReadOnlyBattleState state, UnitId leader, Func<string, Texture2D?> spriteFor)
    {
        ArgumentNullException.ThrowIfNull(state);
        var previous = Visible && _heroes.Count > 0 ? Recipient : (UnitId?)null;
        _heroes = state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player)
            .OrderBy(u => u.Id == leader ? 0 : 1)
            .Select(u => u.Id)
            .ToList();
        if (state.Drops.Count == 0 || _heroes.Count == 0)
        {
            Close();
            return;
        }

        _recipient.Clear();
        foreach (var hero in _heroes)
        {
            _recipient.AddItem(state.GetUnit(hero).Definition.Name);
        }

        var keep = previous is { } chosen ? _heroes.ToList().IndexOf(chosen) : -1;
        _recipient.Select(Math.Max(0, keep));
        foreach (var child in _rows.GetChildren())
        {
            child.QueueFree();
        }

        _shown = state.Drops.Select(d => d.Id).ToList();
        foreach (var drop in state.Drops)
        {
            _rows.AddChild(Row(state, drop, spriteFor));
        }

        _title.Text = $"Loot — {state.Drops.Count} {(state.Drops.Count == 1 ? "stack" : "stacks")}";
        _scroll.CustomMinimumSize = new Vector2(RowWidth + 16, Math.Min(360, (state.Drops.Count * (IconSize + 8)) + 8));
        Visible = true;
        ResetSize();
        var screen = GetViewportRect().Size;
        Position = (screen - Size) / 2;
    }

    /// <summary>Hides the window.</summary>
    public void Close() => Visible = false;

    private HBoxContainer Row(IReadOnlyBattleState state, Drop drop, Func<string, Texture2D?> spriteFor)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(new TextureRect
        {
            Texture = spriteFor(drop.Stack.Id),
            CustomMinimumSize = new Vector2(IconSize, IconSize),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
        });
        var quantity = drop.Stack.Quantity > 1 ? $" ×{drop.Stack.Quantity}" : "";
        var from = state.FindUnit(drop.From)?.Definition.Name ?? drop.From.Value;
        row.AddChild(new Label
        {
            Text = $"{drop.Stack.Item.Name}{quantity}  ·  {from}",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = drop.Stack.Item.Description,
            MouseFilter = MouseFilterEnum.Pass,
        });
        var take = new Button { Text = "Take", FocusMode = FocusModeEnum.None };
        take.Pressed += () => CollectRequested?.Invoke(drop.Id, Recipient);
        row.AddChild(take);
        return row;
    }
}
