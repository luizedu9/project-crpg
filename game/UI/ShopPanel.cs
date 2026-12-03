using Crpg.Core.Battle;
using Crpg.Core.Items;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Talking to a vendor (Rulebook §8.7): first its greeting with "Show me your wares" / "Goodbye", then its wares — one
/// row per offer (icon, item, stock, price, Buy) and a buyer picker (the living heroes with their gold, the leader
/// first). The buyer pays and gets the item. Built in code; asks only: the exploration controller sends the commands.
/// </summary>
public partial class ShopPanel : PanelContainer
{
    private const int IconSize = 28;
    private const int RowWidth = 520;
    private const int ListHeight = 240;
    private const string DefaultGreeting = "Welcome, travellers. Have a look.";
    private Label _title = null!;
    private Label _greeting = null!;
    private HBoxContainer _talkButtons = null!;
    private VBoxContainer _wares = null!;
    private OptionButton _buyer = null!;
    private VBoxContainer _rows = null!;
    private IReadOnlyList<UnitId> _heroes = [];
    private IReadOnlyBattleState? _state;
    private Func<string, Texture2D?> _spriteFor = _ => null;

    /// <summary>The player chose to buy <paramref name="itemId"/> from <see cref="Vendor"/> for <paramref name="buyer"/>.</summary>
    public event Action<UnitId, UnitId, string>? BuyRequested;

    /// <summary>True while shown.</summary>
    public bool IsOpen => Visible;

    /// <summary>The vendor being talked to; null when closed.</summary>
    public UnitId? Vendor { get; private set; }

    /// <summary>A hidden panel with its controls.</summary>
    public static ShopPanel Create()
    {
        var panel = new ShopPanel
        {
            Visible = false,
            MouseFilter = MouseFilterEnum.Stop,
            CustomMinimumSize = new Vector2(RowWidth + 44, 0), // the same width while talking and browsing
        };
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 14);
        }

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        var header = new HBoxContainer();
        panel._title = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        panel._title.AddThemeFontSizeOverride("font_size", 20);
        var close = new Button { Text = "Close (Esc)", FocusMode = FocusModeEnum.None };
        close.Pressed += panel.Close;
        header.AddChild(panel._title);
        header.AddChild(close);
        panel._greeting = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(RowWidth, 0),
        };
        panel._talkButtons = new HBoxContainer();
        panel._talkButtons.AddThemeConstantOverride("separation", 8);
        var wares = new Button { Text = "Show me your wares", FocusMode = FocusModeEnum.None };
        wares.Pressed += panel.ShowWares;
        var goodbye = new Button { Text = "Goodbye", FocusMode = FocusModeEnum.None };
        goodbye.Pressed += panel.Close;
        panel._talkButtons.AddChild(wares);
        panel._talkButtons.AddChild(goodbye);

        panel._wares = new VBoxContainer { Visible = false };
        panel._wares.AddThemeConstantOverride("separation", 8);
        var buyerRow = new HBoxContainer();
        buyerRow.AddChild(new Label { Text = "Buyer (pays and receives):" });
        panel._buyer = new OptionButton { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(220, 0) };
        panel._buyer.ItemSelected += _ => panel.Redraw();
        buyerRow.AddChild(panel._buyer);
        panel._rows = new VBoxContainer { CustomMinimumSize = new Vector2(RowWidth, 0) };
        panel._rows.AddThemeConstantOverride("separation", 4);
        panel._wares.AddChild(buyerRow);
        panel._wares.AddChild(new HSeparator());
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(RowWidth + 16, ListHeight),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        scroll.AddChild(panel._rows);
        panel._wares.AddChild(scroll);

        column.AddChild(header);
        column.AddChild(panel._greeting);
        column.AddChild(panel._talkButtons);
        column.AddChild(panel._wares);
        margin.AddChild(column);
        panel.AddChild(margin);
        return panel;
    }

    /// <summary>
    /// Opens the talk with <paramref name="vendor"/>: its greeting and the two answers. <paramref name="leader"/> is the
    /// buyer picked first; <paramref name="spriteFor"/> gives each item's icon.
    /// </summary>
    public void ShowGreeting(IReadOnlyBattleState state, UnitId vendor, UnitId leader, Func<string, Texture2D?> spriteFor)
    {
        ArgumentNullException.ThrowIfNull(state);
        _state = state;
        _spriteFor = spriteFor;
        Vendor = vendor;
        var unit = state.GetUnit(vendor);
        _title.Text = unit.Definition.Name;
        var greeting = unit.Definition.Greeting.Length > 0 ? unit.Definition.Greeting : DefaultGreeting;
        _greeting.Text = $"“{greeting}”";
        _greeting.Visible = true;
        _talkButtons.Visible = true;
        _wares.Visible = false;
        _heroes = state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player)
            .OrderBy(u => u.Id == leader ? 0 : 1)
            .Select(u => u.Id)
            .ToList();
        FillBuyers(0);
        Place();
    }

    /// <summary>Redraws the wares after a purchase (stock and gold changed); does nothing while the greeting shows.</summary>
    public void Refresh()
    {
        if (IsOpen && _wares.Visible)
        {
            FillBuyers(_buyer.Selected);
            Redraw();
        }
    }

    /// <summary>Hides the window.</summary>
    public void Close()
    {
        Visible = false;
        Vendor = null;
    }

    private void ShowWares()
    {
        _greeting.Visible = false;
        _talkButtons.Visible = false;
        _wares.Visible = true;
        Redraw();
    }

    private UnitId? Buyer => _heroes.Count == 0 ? null : _heroes[Math.Clamp(_buyer.Selected, 0, _heroes.Count - 1)];

    private void FillBuyers(int keep)
    {
        _buyer.Clear();
        foreach (var hero in _heroes)
        {
            var unit = _state!.GetUnit(hero);
            _buyer.AddItem($"{unit.Definition.Name} — {unit.Inventory.Gold} gold");
        }

        if (_heroes.Count > 0)
        {
            _buyer.Select(Math.Clamp(keep, 0, _heroes.Count - 1));
        }
    }

    private void Redraw()
    {
        foreach (var child in _rows.GetChildren())
        {
            _rows.RemoveChild(child); // at once: a queued free still counts in the size until the frame ends
            child.QueueFree();
        }

        if (_state is null || Vendor is not { } vendorId || Buyer is not { } buyer)
        {
            return;
        }

        var vendor = _state.GetUnit(vendorId);
        var gold = _state.GetUnit(buyer).Inventory.Gold;
        foreach (var offer in vendor.Definition.Shop)
        {
            _rows.AddChild(Row(offer, vendor.StockOf(offer.Id), gold, buyer));
        }

        Place();
    }

    private HBoxContainer Row(ShopOffer offer, int stock, int gold, UnitId buyer)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(new TextureRect
        {
            Texture = _spriteFor(offer.Id),
            CustomMinimumSize = new Vector2(IconSize, IconSize),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
        });
        row.AddChild(new Label
        {
            Text = offer.Quantity > 1 ? $"{offer.Item.Name} ×{offer.Quantity}" : offer.Item.Name, // a bundle
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = offer.Item.Description,
            MouseFilter = MouseFilterEnum.Pass,
        });
        row.AddChild(new Label { Text = stock > 0 ? $"{stock} left" : "sold out", CustomMinimumSize = new Vector2(70, 0) });
        row.AddChild(new Label { Text = $"{offer.Price} gold", CustomMinimumSize = new Vector2(70, 0) });
        var why = stock < 1 ? "Sold out" : gold < offer.Price ? "Not enough gold" : "";
        var buy = new Button
        {
            Text = "Buy",
            FocusMode = FocusModeEnum.None,
            Disabled = why.Length > 0,
            TooltipText = why,
        };
        var vendor = Vendor!.Value;
        buy.Pressed += () => BuyRequested?.Invoke(buyer, vendor, offer.Id);
        row.AddChild(buy);
        return row;
    }

    private void Place()
    {
        Visible = true;
        ResetSize();
        Position = (GetViewportRect().Size - Size) / 2;
    }
}
