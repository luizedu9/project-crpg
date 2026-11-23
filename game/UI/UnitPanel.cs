using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Stats and magic pools of the acting unit (top-left, MAGIC_SPEC §9). Refreshed by the HUD after each presentation
/// finishes.
/// </summary>
public partial class UnitPanel : PanelContainer
{
    private static readonly Color ManaColor = new(0.45f, 0.55f, 1f);
    private static readonly Color KineticColor = new(1f, 0.85f, 0.3f);
    private ResourceBar _mana = null!;
    private ResourceBar _kinetic = null!;
    private ResourceBar _thermal = null!;

    /// <summary>The stats text.</summary>
    [Export] public Label Stats { get; set; } = null!;

    /// <summary>Container the three resource bars are created in.</summary>
    [Export] public VBoxContainer Bars { get; set; } = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        Visible = false;
        _mana = AddBar();
        _kinetic = AddBar();
        _thermal = AddBar();
    }

    /// <summary>
    /// Shows <paramref name="unit"/>, or hides the panel for null. Move / Action / bonus action left appear only when
    /// <paramref name="isActive"/> (they are per turn); the reaction always shows (it lasts the round).
    /// </summary>
    public void ShowUnit(Unit? unit, bool isActive = false)
    {
        Visible = unit is not null;
        if (unit is null)
        {
            return;
        }

        var definition = unit.Definition;
        Stats.Text =
            $"{definition.Name}  ({unit.Faction})\n" +
            $"HP {unit.Hp}/{unit.MaxHp}   {Crpg.Game.UI.TooltipText.ForArmor(unit)}\n" +
            $"Speed {definition.Speed}   Mass {unit.Mass}\n" +
            $"{Crpg.Game.UI.TooltipText.ForAttributes(unit)}\n" +
            (isActive
                ? $"Move {unit.Resources.MovePoints}   Action {unit.Resources.Actions}   Bonus {unit.Resources.BonusActions}   "
                : "") +
            $"Reaction {(unit.HasReaction ? "ready" : "spent")}\n" +
            $"Weapon: {Crpg.Game.UI.TooltipText.ForWeapon(unit)}" +
            (unit.Conditions.Count > 0 ? $"\n{Crpg.Game.UI.TooltipText.ForConditions(unit)}" : "");
        _mana.SetPool("Mana", unit.Mana, ManaColor);
        _mana.Visible = unit.Mana.Max > 0;
        _kinetic.SetPool("Kinetic", unit.Kinetic, KineticColor);
        _thermal.SetPool("Thermal", unit.Thermal, Colors.White);
    }

    private ResourceBar AddBar()
    {
        var bar = new ResourceBar();
        Bars.AddChild(bar);
        return bar;
    }
}
