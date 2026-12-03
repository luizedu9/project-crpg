using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The small menu that opens at the mouse when the player clicks a fallen ally (Rulebook §3.3): Stabilize and Administer
/// on a Downed ally in combat, each hero's Rousing Draught on an Unconscious one outside combat. Built in code; a disabled
/// entry's tooltip says why.
/// </summary>
public partial class AidMenu : PopupMenu
{
    private readonly List<Action> _actions = [];

    /// <summary>One entry: its label, whether it can be chosen now, its tooltip and what choosing it does.</summary>
    public sealed record Option(string Label, bool Enabled, string Tooltip, Action Chosen);

    /// <summary>A hidden menu.</summary>
    public static AidMenu Create()
    {
        var menu = new AidMenu();
        menu.IdPressed += menu.OnIdPressed;
        return menu;
    }

    /// <summary>Shows <paramref name="options"/> under <paramref name="title"/> at the mouse.</summary>
    public void Open(string title, IReadOnlyList<Option> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        Clear();
        _actions.Clear();
        AddSeparator(title);
        foreach (var option in options)
        {
            AddItem(option.Label, _actions.Count);
            var index = ItemCount - 1;
            SetItemDisabled(index, !option.Enabled);
            SetItemTooltip(index, option.Tooltip);
            _actions.Add(option.Chosen);
        }

        Position = (Vector2I)GetTree().Root.GetMousePosition();
        ResetSize();
        Popup();
    }

    private void OnIdPressed(long id)
    {
        if (id >= 0 && id < _actions.Count)
        {
            _actions[(int)id]();
        }
    }
}
