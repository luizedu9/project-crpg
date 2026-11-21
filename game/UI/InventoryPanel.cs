using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Inventory of the acting hero (spec §3.12): every carried weapon with its sprite and abilities; the equipped one is
/// marked; pressing another weapon's button asks to equip it. Opened with I, only during the player's own turn.
/// </summary>
public partial class InventoryPanel : PanelContainer
{
    private const int IconSize = 40;

    /// <summary>The player chose to equip <paramref name="weaponId"/>.</summary>
    [Signal] public delegate void WeaponSelectedEventHandler(string weaponId);

    /// <summary>The close button was pressed.</summary>
    [Signal] public delegate void CloseRequestedEventHandler();

    /// <summary>Heading ("Fighter — Inventory").</summary>
    [Export] public Label TitleLabel { get; set; } = null!;

    /// <summary>Container the weapon rows are created in.</summary>
    [Export] public VBoxContainer Rows { get; set; } = null!;

    /// <summary>Closes the panel.</summary>
    [Export] public Button CloseButton { get; set; } = null!;

    /// <summary>True while shown.</summary>
    public bool IsOpen => Visible;

    /// <inheritdoc />
    public override void _Ready()
    {
        Visible = false;
        CloseButton.FocusMode = FocusModeEnum.None;
        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
    }

    /// <summary>Shows <paramref name="unit"/>'s weapons; <paramref name="spriteFor"/> gives each weapon's icon.</summary>
    public void ShowInventory(Unit unit, Func<string, Texture2D?> spriteFor)
    {
        TitleLabel.Text = $"{unit.Definition.Name} — Inventory";
        foreach (var child in Rows.GetChildren())
        {
            child.QueueFree();
        }

        if (unit.Inventory.Count == 0)
        {
            Rows.AddChild(new Label { Text = "No weapons." });
        }

        foreach (var weapon in unit.Inventory)
        {
            var equipped = unit.EquippedWeapon?.Id == weapon.Id;
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 12);
            row.AddChild(new TextureRect
            {
                Texture = spriteFor(weapon.Id),
                CustomMinimumSize = new Vector2(IconSize, IconSize),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            });
            var abilities = string.Join("\n", weapon.Abilities.Select(Crpg.Game.UI.TooltipText.ForAbility));
            var button = new Button
            {
                Text = $"{weapon.Name}{(equipped ? "  (equipped)" : "")}\n{abilities}",
                Disabled = equipped,
                FocusMode = FocusModeEnum.None,
                Alignment = HorizontalAlignment.Left,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            var id = weapon.Id;
            button.Pressed += () => EmitSignal(SignalName.WeaponSelected, id);
            row.AddChild(button);
            Rows.AddChild(row);
        }

        Visible = true;
    }

    /// <summary>Hides the panel.</summary>
    public void Close() => Visible = false;
}
