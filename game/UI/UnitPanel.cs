using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>Stats of the acting unit (top-left). Refreshed by the controller after each presentation finishes.</summary>
public partial class UnitPanel : PanelContainer
{
    /// <summary>The stats text.</summary>
    [Export] public Label Stats { get; set; } = null!;

    /// <inheritdoc />
    public override void _Ready() => Visible = false;

    /// <summary>Shows <paramref name="unit"/>, or hides the panel for null.</summary>
    public void ShowUnit(Unit? unit)
    {
        Visible = unit is not null;
        if (unit is null)
        {
            return;
        }

        var definition = unit.Definition;
        var abilities = string.Join(", ", unit.Abilities.Select(a => a.Name));
        Stats.Text =
            $"{definition.Name}  ({unit.Faction})\n" +
            $"HP {unit.Hp}/{definition.MaxHp}   AC {unit.ArmorClass}   Speed {definition.Speed}\n" +
            $"Move {unit.Resources.MovePoints}   Action {unit.Resources.Actions}\n" +
            $"Weapon: {unit.EquippedWeapon?.Name ?? "none"}   ({unit.Inventory.Count} carried)\n" +
            $"{(abilities.Length > 0 ? abilities : "No abilities")}";
    }
}
