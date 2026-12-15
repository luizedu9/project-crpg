using Crpg.Core.Items;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// A unit's equipment as slot buttons (Rulebook §8), shared by the inventory and the unit sheet: the body slots laid out
/// as a figure, then the hands and the ammunition. Each filled slot shows its item's icon and name with the item tooltip;
/// empty slots are dimmed. With a click handler the slots are buttons and clicking a filled one calls it (the inventory
/// puts the item away); without one they are plain framed cells, not buttons (the unit sheet).
/// </summary>
public static class EquipmentView
{
    /// <summary>Widest an item icon is drawn on a slot button.</summary>
    public const int IconSize = 32;

    private const float BodySlotWidth = 96;
    private const float GearSlotWidth = 300;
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

    /// <summary>
    /// The slots of <paramref name="inventory"/> under a heading <paramref name="title"/>; <paramref name="spriteFor"/>
    /// gives each item's icon. Each slot's button is added to <paramref name="buttons"/> when given.
    /// </summary>
    public static VBoxContainer Build(
        Inventory inventory,
        Func<string, Texture2D?> spriteFor,
        string title,
        Action<EquipmentSlot>? onSlot = null,
        IDictionary<EquipmentSlot, Button>? buttons = null)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(spriteFor);
        var column = Column(title);
        var body = new GridContainer { Columns = 3 };
        body.AddThemeConstantOverride("h_separation", 6);
        body.AddThemeConstantOverride("v_separation", 6);
        foreach (var slot in BodyLayout)
        {
            body.AddChild(slot is { } s
                ? Slot(inventory, s, spriteFor, new Vector2(BodySlotWidth, 0), onSlot, buttons)
                : new Control { CustomMinimumSize = new Vector2(BodySlotWidth, 0), MouseFilter = Control.MouseFilterEnum.Ignore });
        }

        column.AddChild(body);
        column.AddChild(new HSeparator());
        foreach (var slot in GearSlots)
        {
            column.AddChild(Slot(inventory, slot, spriteFor, new Vector2(GearSlotWidth, 0), onSlot, buttons));
        }

        return column;
    }

    /// <summary>A column headed by <paramref name="title"/> (font size 16).</summary>
    public static VBoxContainer Column(string title)
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        var label = new Label { Text = title };
        label.AddThemeFontSizeOverride("font_size", 16);
        column.AddChild(label);
        return column;
    }

    /// <summary>Item buttons draw icons at most <see cref="IconSize"/> wide.</summary>
    public static T WithIconSize<T>(T button)
        where T : Button
    {
        ArgumentNullException.ThrowIfNull(button);
        button.AddThemeConstantOverride("icon_max_width", IconSize);
        return button;
    }

    private static Control Slot(
        Inventory inventory,
        EquipmentSlot slot,
        Func<string, Texture2D?> spriteFor,
        Vector2 size,
        Action<EquipmentSlot>? onSlot,
        IDictionary<EquipmentSlot, Button>? buttons) => onSlot is null
        ? Cell(inventory, slot, spriteFor, size)
        : SlotButton(inventory, slot, spriteFor, size, onSlot, buttons);

    /// <summary>A read-only slot: a framed cell with the item's icon and name (the slot's name, dimmed, when empty).</summary>
    private static PanelContainer Cell(Inventory inventory, EquipmentSlot slot, Func<string, Texture2D?> spriteFor, Vector2 size)
    {
        var stack = inventory.InSlot(slot);
        var name = Crpg.Game.UI.TooltipText.ForSlot(slot);
        var gear = GearSlots.Contains(slot);
        var cell = new PanelContainer { CustomMinimumSize = size, MouseFilter = Control.MouseFilterEnum.Stop };
        var frame = new StyleBoxFlat { BgColor = new Color(0.059f, 0.098f, 0.176f), BorderColor = new Color(0.333f, 0.333f, 0.333f) };
        frame.SetBorderWidthAll(1);
        frame.SetCornerRadiusAll(3);
        frame.SetContentMarginAll(4);
        cell.AddThemeStyleboxOverride("panel", frame);
        var row = new HBoxContainer
        {
            Alignment = gear ? BoxContainer.AlignmentMode.Begin : BoxContainer.AlignmentMode.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddThemeConstantOverride("separation", 4);
        cell.AddChild(row);
        var label = new Label { VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (stack is not null)
        {
            var twoHanded = stack.Item is WeaponDefinition { TwoHanded: true } ? " (2H)" : "";
            var count = stack.Quantity > 1 ? $" ×{stack.Quantity}" : "";
            label.Text = gear ? $"{name}: {stack.Item.Name}{twoHanded}{count}" : stack.Item.Name;
            row.AddChild(new TextureRect
            {
                Texture = spriteFor(stack.Id),
                CustomMinimumSize = new Vector2(IconSize, IconSize),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
            cell.TooltipText = Crpg.Game.UI.TooltipText.ForItem(stack.Item, stack.Quantity);
        }
        else
        {
            var blocked = inventory.IsBlocked(slot);
            label.Text = gear ? $"{name}: {(blocked ? "blocked" : "—")}" : name;
            label.Modulate = DimColor; // the frame stays visible, only the slot's name is dimmed
            cell.TooltipText = blocked ? "Blocked by a two-handed weapon." : $"{name}: empty.";
        }

        row.AddChild(label);
        return cell;
    }

    private static Button SlotButton(
        Inventory inventory,
        EquipmentSlot slot,
        Func<string, Texture2D?> spriteFor,
        Vector2 size,
        Action<EquipmentSlot> onSlot,
        IDictionary<EquipmentSlot, Button>? buttons)
    {
        var stack = inventory.InSlot(slot);
        var name = Crpg.Game.UI.TooltipText.ForSlot(slot);
        var gear = GearSlots.Contains(slot);
        var button = WithIconSize(new Button
        {
            CustomMinimumSize = size,
            FocusMode = Control.FocusModeEnum.None,
            Alignment = gear ? HorizontalAlignment.Left : HorizontalAlignment.Center,
        });
        if (stack is not null)
        {
            var twoHanded = stack.Item is WeaponDefinition { TwoHanded: true } ? " (2H)" : "";
            var count = stack.Quantity > 1 ? $" ×{stack.Quantity}" : "";
            button.Text = gear ? $"{name}: {stack.Item.Name}{twoHanded}{count}" : stack.Item.Name;
            button.Icon = spriteFor(stack.Id);
            button.TooltipText = $"{Crpg.Game.UI.TooltipText.ForItem(stack.Item, stack.Quantity)}\nClick to put it away.";
            button.Pressed += () => onSlot(slot);
        }
        else
        {
            var blocked = inventory.IsBlocked(slot);
            button.Text = gear ? $"{name}: {(blocked ? "blocked" : "—")}" : name;
            button.Disabled = true;
            button.Modulate = DimColor;
            button.TooltipText = blocked ? "Blocked by a two-handed weapon." : $"{name}: empty.";
        }

        if (buttons is not null)
        {
            buttons[slot] = button;
        }

        return button;
    }
}
