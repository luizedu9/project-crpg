using Crpg.Core.Battle;
using Crpg.Core.Items;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Trading between heroes outside combat (Rulebook §8.1): pick who gives and who receives; the giver's bag is listed with
/// Give 1 / Give all, and an amount of its gold can be handed over. Equipped items must be put away first. Built in
/// code; opened with T; asks only: the exploration controller sends the commands.
/// </summary>
public partial class TradePanel : PanelContainer
{
    private const int IconSize = 28;
    private const int RowWidth = 520;
    private const int ListHeight = 240;
    private OptionButton _from = null!;
    private OptionButton _to = null!;
    private VBoxContainer _rows = null!;
    private ScrollContainer _scroll = null!;
    private Label _gold = null!;
    private SpinBox _amount = null!;
    private Button _giveGold = null!;
    private IReadOnlyList<UnitId> _heroes = [];
    private IReadOnlyBattleState? _state;
    private Func<string, Texture2D?> _spriteFor = _ => null;

    /// <summary>The player chose to hand an item: giver, recipient, item id, quantity.</summary>
    public event Action<UnitId, UnitId, string, int>? GiveItemRequested;

    /// <summary>The player chose to hand gold: giver, recipient, amount.</summary>
    public event Action<UnitId, UnitId, int>? GiveGoldRequested;

    /// <summary>True while shown.</summary>
    public bool IsOpen => Visible;

    /// <summary>A hidden panel with its controls.</summary>
    public static TradePanel Create()
    {
        var panel = new TradePanel { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 14);
        }

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        var header = new HBoxContainer();
        var title = new Label { Text = "Trade", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        title.AddThemeFontSizeOverride("font_size", 20);
        var close = new Button { Text = "Close (T)", FocusMode = FocusModeEnum.None };
        close.Pressed += panel.Close;
        header.AddChild(title);
        header.AddChild(close);

        var pick = new HBoxContainer();
        pick.AddThemeConstantOverride("separation", 8);
        panel._from = new OptionButton { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(180, 0) };
        panel._to = new OptionButton { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(180, 0) };
        panel._from.ItemSelected += _ => panel.Redraw();
        panel._to.ItemSelected += _ => panel.Redraw();
        pick.AddChild(new Label { Text = "From:" });
        pick.AddChild(panel._from);
        pick.AddChild(new Label { Text = "To:" });
        pick.AddChild(panel._to);

        var goldRow = new HBoxContainer();
        goldRow.AddThemeConstantOverride("separation", 8);
        panel._gold = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        panel._amount = new SpinBox { MinValue = 1, Step = 1, CustomMinimumSize = new Vector2(90, 0) };
        panel._giveGold = new Button { Text = "Give gold", FocusMode = FocusModeEnum.None };
        panel._giveGold.Pressed += () =>
        {
            if (panel.Pair is var (from, to))
            {
                panel.GiveGoldRequested?.Invoke(from, to, (int)panel._amount.Value);
            }
        };
        goldRow.AddChild(panel._gold);
        goldRow.AddChild(panel._amount);
        goldRow.AddChild(panel._giveGold);

        panel._rows = new VBoxContainer { CustomMinimumSize = new Vector2(RowWidth, 0) };
        panel._rows.AddThemeConstantOverride("separation", 4);
        panel._scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(RowWidth + 16, ListHeight),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        panel._scroll.AddChild(panel._rows);
        var hint = new Label
        {
            Text = "Equipped items stay with their owner: put them away in the inventory (I) first.",
            Modulate = new Color(1f, 1f, 1f, 0.6f),
        };

        column.AddChild(header);
        column.AddChild(pick);
        column.AddChild(new HSeparator());
        column.AddChild(goldRow);
        column.AddChild(new HSeparator());
        column.AddChild(panel._scroll);
        column.AddChild(hint);
        margin.AddChild(column);
        panel.AddChild(margin);
        return panel;
    }

    /// <summary>
    /// Opens the window for the living heroes: <paramref name="leader"/> gives, the next hero receives.
    /// <paramref name="spriteFor"/> gives each item's icon.
    /// </summary>
    public void ShowTrade(IReadOnlyBattleState state, UnitId leader, Func<string, Texture2D?> spriteFor)
    {
        ArgumentNullException.ThrowIfNull(state);
        _state = state;
        _spriteFor = spriteFor;
        _heroes = state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player)
            .Select(u => u.Id)
            .ToList();
        var at = Math.Max(0, _heroes.ToList().IndexOf(leader));
        Fill(_from, at);
        Fill(_to, _heroes.Count > 1 ? (at + 1) % _heroes.Count : at);
        Redraw();
    }

    /// <summary>Redraws after a hand-over (bags and gold changed), keeping both picks.</summary>
    public void Refresh()
    {
        if (IsOpen)
        {
            Redraw();
        }
    }

    /// <summary>Hides the window.</summary>
    public void Close() => Visible = false;

    private (UnitId From, UnitId To)? Pair =>
        _heroes.Count < 2 || _from.Selected < 0 || _to.Selected < 0 || _from.Selected == _to.Selected
            ? null
            : (_heroes[_from.Selected], _heroes[_to.Selected]);

    private void Fill(OptionButton picker, int selected)
    {
        picker.Clear();
        foreach (var hero in _heroes)
        {
            picker.AddItem(_state!.GetUnit(hero).Definition.Name);
        }

        if (_heroes.Count > 0)
        {
            picker.Select(selected);
        }
    }

    private void Redraw()
    {
        foreach (var child in _rows.GetChildren())
        {
            _rows.RemoveChild(child); // at once: a queued free still counts in the size until the frame ends
            child.QueueFree();
        }

        if (_state is null || _heroes.Count == 0)
        {
            return;
        }

        var giver = _state.GetUnit(_heroes[Math.Max(0, _from.Selected)]);
        var pair = Pair;
        var gold = giver.Inventory.Gold;
        _gold.Text = $"{giver.Definition.Name} has {gold} gold";
        _amount.MaxValue = Math.Max(1, gold);
        _giveGold.Disabled = pair is null || gold < 1;
        _giveGold.TooltipText = pair is null ? "Pick two different heroes" : gold < 1 ? "No gold" : "";
        foreach (var stack in giver.Inventory.Bag)
        {
            _rows.AddChild(Row(stack, pair));
        }

        if (giver.Inventory.Bag.Count == 0)
        {
            _rows.AddChild(new Label { Text = "Nothing in the bag.", Modulate = new Color(1f, 1f, 1f, 0.6f) });
        }

        Visible = true;
        ResetSize();
        Position = (GetViewportRect().Size - Size) / 2;
    }

    private HBoxContainer Row(ItemStack stack, (UnitId From, UnitId To)? pair)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(new TextureRect
        {
            Texture = _spriteFor(stack.Id),
            CustomMinimumSize = new Vector2(IconSize, IconSize),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
        });
        row.AddChild(new Label
        {
            Text = stack.Quantity > 1 ? $"{stack.Item.Name} ×{stack.Quantity}" : stack.Item.Name,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = stack.Item.Description,
            MouseFilter = MouseFilterEnum.Pass,
        });
        AddGive(row, "Give 1", stack, 1, pair);
        if (stack.Quantity > 1)
        {
            AddGive(row, "Give all", stack, stack.Quantity, pair);
        }

        return row;
    }

    private void AddGive(HBoxContainer row, string text, ItemStack stack, int quantity, (UnitId From, UnitId To)? pair)
    {
        var button = new Button
        {
            Text = text,
            FocusMode = FocusModeEnum.None,
            Disabled = pair is null,
            TooltipText = pair is null ? "Pick two different heroes" : "",
        };
        if (pair is var (from, to))
        {
            button.Pressed += () => GiveItemRequested?.Invoke(from, to, stack.Id, quantity);
        }

        row.AddChild(button);
    }
}
