using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Initiative order across the top (spec §6.4), driven by battle events; the active unit is highlighted. Hidden until
/// <see cref="BattleStarted"/> gives the order (while initiative is rolled) and when no entries are left.
/// </summary>
public partial class TurnOrderBar : PanelContainer
{
    private readonly Dictionary<UnitId, Label> _entries = new();
    private IReadOnlyBattleState _state = null!;

    /// <summary>Container the entries are created in.</summary>
    [Export] public HBoxContainer Row { get; set; } = null!;

    /// <summary>Text color of player entries.</summary>
    [Export] public Color PlayerColor { get; set; } = new("8ec5ff");

    /// <summary>Text color of enemy entries.</summary>
    [Export] public Color EnemyColor { get; set; } = new("ff9a94");

    /// <summary>Opacity of entries that are not acting.</summary>
    [Export] public float InactiveAlpha { get; set; } = 0.45f;

    /// <summary>Uses <paramref name="state"/> to look up names and factions.</summary>
    public void Initialize(IReadOnlyBattleState state) => _state = state;

    /// <inheritdoc />
    public override void _Ready() => Visible = false;

    /// <summary>Rebuilds on <see cref="BattleStarted"/>, highlights on <see cref="TurnStarted"/>, removes on <see cref="UnitDefeated"/>.</summary>
    public void OnBattleEvent(IBattleEvent battleEvent)
    {
        switch (battleEvent)
        {
            case BattleStarted started:
                Build(started.TurnOrder);
                break;
            case TurnStarted turn:
                foreach (var (id, label) in _entries)
                {
                    label.Modulate = new Color(1, 1, 1, id == turn.Unit ? 1f : InactiveAlpha);
                }

                break;
            case UnitDefeated defeated when _entries.Remove(defeated.Unit, out var gone):
                gone.QueueFree();
                Visible = _entries.Count > 0;
                break;
        }
    }

    private void Build(IReadOnlyList<UnitId> order)
    {
        foreach (var label in _entries.Values)
        {
            label.QueueFree();
        }

        _entries.Clear();
        foreach (var id in order)
        {
            var unit = _state.GetUnit(id);
            var label = new Label { Text = unit.Definition.Name, Modulate = new Color(1, 1, 1, InactiveAlpha) };
            label.AddThemeColorOverride("font_color", unit.Faction == Faction.Player ? PlayerColor : EnemyColor);
            Row.AddChild(label);
            _entries[id] = label;
        }

        Visible = _entries.Count > 0;
    }
}
