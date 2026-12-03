using Crpg.Core.Items;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Inventory of the acting hero (Rulebook §8): equipment on the left (body slots, hands, ammunition), the bag
/// on the right. Clicking a bag item asks to equip it; double-clicking a consumable asks to use it; clicking a filled
/// slot asks to put it away. Hovering a bag item
/// highlights the slots it fits. Opened with I, only during the player's own turn. Opaque; anchored top-left and sized to
/// its contents each time it is shown (so moving it never stretches it); first shown left of center, vertically
/// centered; dragging the title bar moves it (kept inside the screen; it stays where it was left).
/// </summary>
public partial class InventoryPanel : PanelContainer
{
    private const int IconSize = 32;
    private static readonly Color FitColor = new(0.55f, 1f, 0.55f);
    private static readonly Color DimColor = new(1f, 1f, 1f, 0.45f);

    /// <summary>Body slots laid out as a figure: 3 columns, null = spacer.</summary>
    private static readonly EquipmentSlot?[] BodyLayout =
    [
        null, EquipmentSlot.Head, null,
        null, EquipmentSlot.Neck, null,
        EquipmentSlot.Ring1, EquipmentSlot.Chest, EquipmentSlot.Ring2,
        null, EquipmentSlot.Hands, null,
        null, EquipmentSlot.Feet, null,
    ];

    private static readonly EquipmentSlot[] GearSlots =
        [EquipmentSlot.RightHand, EquipmentSlot.LeftHand, EquipmentSlot.Ammunition];

    private readonly Dictionary<EquipmentSlot, Button> _slotButtons = [];
    private const float FirstLeft = 240;
    private bool _dragging;
    private bool _placed;

    /// <summary>The player chose to equip the bag item <paramref name="itemId"/>.</summary>
    [Signal] public delegate void ItemSelectedEventHandler(string itemId);

    /// <summary>The player double-clicked the consumable <paramref name="itemId"/> in the bag to use it.</summary>
    [Signal] public delegate void ItemUsedEventHandler(string itemId);

    /// <summary>The player chose to put away the item in <paramref name="slot"/> (an <see cref="EquipmentSlot"/>).</summary>
    [Signal] public delegate void SlotSelectedEventHandler(int slot);

    /// <summary>The close button was pressed.</summary>
    [Signal] public delegate void CloseRequestedEventHandler();

    /// <summary>Heading ("Vanguard — Inventory").</summary>
    [Export] public Label TitleLabel { get; set; } = null!;

    /// <summary>Container the equipment and bag columns are created in.</summary>
    [Export] public HBoxContainer Content { get; set; } = null!;

    /// <summary>Closes the panel.</summary>
    [Export] public Button CloseButton { get; set; } = null!;

    /// <summary>True while shown.</summary>
    public bool IsOpen => Visible;

    /// <inheritdoc />
    public override void _Ready()
    {
        Visible = false;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.11f, 0.12f, 0.15f),
            BorderColor = new Color(0.35f, 0.37f, 0.45f),
            BorderWidthLeft = 2,
            BorderWidthTop = 2,
            BorderWidthRight = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4,
        });
        var header = TitleLabel.GetParent<Control>();
        header.MouseFilter = MouseFilterEnum.Stop;
        header.MouseDefaultCursorShape = CursorShape.Move;
        header.TooltipText = "Drag to move";
        header.GuiInput += OnHeaderInput;
        CloseButton.FocusMode = FocusModeEnum.None;
        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
    }

    /// <summary>Shows <paramref name="unit"/>'s equipment and bag; <paramref name="spriteFor"/> gives each item's icon.</summary>
    public void ShowInventory(Unit unit, Func<string, Texture2D?> spriteFor)
    {
        ArgumentNullException.ThrowIfNull(unit);
        TitleLabel.Text = $"{unit.Definition.Name} — Inventory · {unit.Inventory.Gold} gold";
        foreach (var child in Content.GetChildren())
        {
            Content.RemoveChild(child); // out now: a queued-only child would still count toward the size this frame
            child.QueueFree();
        }

        _slotButtons.Clear();
        Content.AddChild(BuildEquipment(unit.Inventory, spriteFor));
        Content.AddChild(new VSeparator());
        Content.AddChild(BuildBag(unit.Inventory, spriteFor));
        Visible = true;
        Callable.From(Fit).CallDeferred(); // after the new contents are in
    }

    /// <summary>Hides the panel.</summary>
    public void Close()
    {
        _dragging = false;
        Visible = false;
    }

    /// <summary>Dragging the title bar with the left button moves the panel.</summary>
    private void OnHeaderInput(InputEvent input)
    {
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                _dragging = button.Pressed;
                AcceptEvent();
                break;
            case InputEventMouseMotion motion when _dragging:
                Position += motion.Relative;
                KeepOnScreen();
                AcceptEvent();
                break;
        }
    }

    /// <summary>
    /// Shrinks the panel to its contents (another hero's bag may be smaller), places it the first time, and keeps it on
    /// screen.
    /// </summary>
    private void Fit()
    {
        ResetSize();
        if (!_placed)
        {
            Position = new Vector2(FirstLeft, (GetViewportRect().Size.Y - Size.Y) / 2);
            _placed = true;
        }

        KeepOnScreen();
    }

    /// <summary>Clamps the panel inside the screen.</summary>
    private void KeepOnScreen()
    {
        var screen = GetViewportRect().Size;
        Position = new Vector2(
            Mathf.Clamp(Position.X, 0, Mathf.Max(0, screen.X - Size.X)),
            Mathf.Clamp(Position.Y, 0, Mathf.Max(0, screen.Y - Size.Y)));
    }

    private Control BuildEquipment(Inventory inventory, Func<string, Texture2D?> spriteFor)
    {
        var column = Column("Equipment");
        var body = new GridContainer { Columns = 3 };
        body.AddThemeConstantOverride("h_separation", 6);
        body.AddThemeConstantOverride("v_separation", 6);
        foreach (var slot in BodyLayout)
        {
            body.AddChild(slot is { } s
                ? SlotButton(inventory, s, spriteFor, new Vector2(96, 0))
                : new Control { CustomMinimumSize = new Vector2(96, 0) });
        }

        column.AddChild(body);
        column.AddChild(new HSeparator());
        foreach (var slot in GearSlots)
        {
            column.AddChild(SlotButton(inventory, slot, spriteFor, new Vector2(300, 0)));
        }

        return column;
    }

    private Button SlotButton(Inventory inventory, EquipmentSlot slot, Func<string, Texture2D?> spriteFor, Vector2 size)
    {
        var stack = inventory.InSlot(slot);
        var name = Crpg.Game.UI.TooltipText.ForSlot(slot);
        var gear = GearSlots.Contains(slot);
        var button = WithIconSize(new Button
        {
            CustomMinimumSize = size,
            FocusMode = FocusModeEnum.None,
            Alignment = gear ? HorizontalAlignment.Left : HorizontalAlignment.Center,
        });
        if (stack is not null)
        {
            var twoHanded = stack.Item is WeaponDefinition { TwoHanded: true } ? " (2H)" : "";
            var count = stack.Quantity > 1 ? $" ×{stack.Quantity}" : "";
            button.Text = gear ? $"{name}: {stack.Item.Name}{twoHanded}{count}" : stack.Item.Name;
            button.Icon = spriteFor(stack.Id);
            button.TooltipText = $"{Crpg.Game.UI.TooltipText.ForItem(stack.Item, stack.Quantity)}\nClick to put it away.";
            button.Pressed += () => EmitSignal(SignalName.SlotSelected, (int)slot);
        }
        else
        {
            var blocked = inventory.IsBlocked(slot);
            button.Text = gear ? $"{name}: {(blocked ? "blocked" : "—")}" : name;
            button.Disabled = true;
            button.Modulate = DimColor;
            button.TooltipText = blocked ? "Blocked by a two-handed weapon." : $"{name}: empty.";
        }

        _slotButtons[slot] = button;
        return button;
    }

    private VBoxContainer BuildBag(Inventory inventory, Func<string, Texture2D?> spriteFor)
    {
        var column = Column("Bag");
        column.CustomMinimumSize = new Vector2(240, 0);
        if (inventory.Bag.Count == 0)
        {
            column.AddChild(new Label { Text = "Empty.", Modulate = DimColor });
        }

        foreach (var stack in inventory.Bag)
        {
            var count = stack.Quantity > 1 ? $" ×{stack.Quantity}" : "";
            var usable = stack.Item is ConsumableDefinition;
            var hint = stack.Item.IsEquippable ? "\nClick to equip." : usable ? "\nDouble-click to use." : "";
            var button = WithIconSize(new Button
            {
                Text = $"{stack.Item.Name}{count}",
                Icon = spriteFor(stack.Id),
                Disabled = !stack.Item.IsEquippable && !usable,
                FocusMode = FocusModeEnum.None,
                Alignment = HorizontalAlignment.Left,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                TooltipText = $"{Crpg.Game.UI.TooltipText.ForItem(stack.Item, stack.Quantity)}{hint}",
            });
            var id = stack.Id;
            var slots = stack.Item.Slots;
            if (usable)
            {
                button.GuiInput += input =>
                {
                    if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, DoubleClick: true, Pressed: true })
                    {
                        EmitSignal(SignalName.ItemUsed, id);
                    }
                };
            }
            else
            {
                button.Pressed += () => EmitSignal(SignalName.ItemSelected, id);
            }

            button.MouseEntered += () => HighlightSlots(slots);
            button.MouseExited += () => HighlightSlots([]);
            column.AddChild(button);
        }

        return column;
    }

    /// <summary>Tints the slots an item fits; empty slots keep their dim look otherwise.</summary>
    private void HighlightSlots(IReadOnlyList<EquipmentSlot> slots)
    {
        foreach (var (slot, button) in _slotButtons)
        {
            button.SelfModulate = slots.Contains(slot) ? FitColor : Colors.White;
        }
    }

    private static VBoxContainer Column(string title)
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        var label = new Label { Text = title };
        label.AddThemeFontSizeOverride("font_size", 16);
        column.AddChild(label);
        return column;
    }

    /// <summary>Item buttons draw icons at most <see cref="IconSize"/> wide.</summary>
    private static T WithIconSize<T>(T button)
        where T : Button
    {
        button.AddThemeConstantOverride("icon_max_width", IconSize);
        return button;
    }
}
