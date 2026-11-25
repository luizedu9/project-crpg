using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Initiative order across the top (spec §6.4) as portraits with HP, driven by battle events; ally and enemy frames
/// differ and the acting unit's frame is gold and larger. Hidden until <see cref="BattleStarted"/> gives the order
/// (while initiative is rolled) and when no entries are left. Hovering a portrait raises <see cref="PortraitHovered"/>.
/// </summary>
public partial class TurnOrderBar : PanelContainer
{
    private readonly Dictionary<UnitId, TurnPortrait> _entries = new();
    private readonly List<Control> _outside = [];
    private List<UnitId> _outsideIds = [];
    private UnitId? _outsideSelected;
    private IReadOnlyBattleState _state = null!;
    private IReadOnlyDictionary<UnitId, Texture2D?> _portraits = new Dictionary<UnitId, Texture2D?>();
    private UnitId? _active;
    private UnitId? _hovered;

    /// <summary>Raised with the hovered portrait (its unit and control), and with null when the mouse leaves it.</summary>
    public event Action<UnitId?, Control?>? PortraitHovered;

    /// <summary>Raised with the portrait's unit on a left click (exploration: that party member leads).</summary>
    public event Action<UnitId>? PortraitClicked;

    /// <summary>Container the portraits are created in.</summary>
    [Export] public HBoxContainer Row { get; set; } = null!;

    /// <summary>Frame color of player portraits.</summary>
    [Export] public Color PlayerColor { get; set; } = new("5aa2ff");

    /// <summary>Frame color of enemy portraits.</summary>
    [Export] public Color EnemyColor { get; set; } = new("e0584f");

    /// <summary>Frame color of the acting unit's portrait.</summary>
    [Export] public Color ActiveColor { get; set; } = new("ffcf40");

    /// <summary>Side of a portrait picture, in pixels.</summary>
    [Export] public float PortraitSize { get; set; } = 48f;

    /// <summary>How much larger the acting unit's portrait is.</summary>
    [Export] public float ActiveScale { get; set; } = 1.25f;

    /// <summary>Uses <paramref name="state"/> for names, factions and HP; <paramref name="portraits"/> by unit (null = initials).</summary>
    public void Initialize(IReadOnlyBattleState state, IReadOnlyDictionary<UnitId, Texture2D?> portraits)
    {
        _state = state;
        _portraits = portraits;
    }

    /// <inheritdoc />
    public override void _Ready() => Visible = false;

    /// <summary>
    /// Rebuilds on <see cref="BattleStarted"/>, highlights on <see cref="TurnStarted"/>, updates HP on
    /// <see cref="DamageDealt"/> / <see cref="UnitHealed"/>, removes on <see cref="UnitDefeated"/>.
    /// </summary>
    public void OnBattleEvent(IBattleEvent battleEvent)
    {
        switch (battleEvent)
        {
            case BattleStarted started:
                Build(started.TurnOrder);
                break;
            case CombatJoined joined:
                var active = _active;
                Build(joined.TurnOrder);
                _active = active;
                foreach (var (id, portrait) in _entries)
                {
                    Highlight(id, portrait);
                }

                break;
            case ExplorationStarted:
                Build([]); // the exploration controller shows the party (ShowParty)
                break;
            case OpportunityAttackMade made when _entries.TryGetValue(made.Attacker, out var reacted):
                reacted.SetReaction(false);
                break;
            case ReactionUsed used when _entries.TryGetValue(used.Reactor, out var spent):
                spent.SetReaction(false);
                break;
            case TurnStarted turn:
                if (_entries.TryGetValue(turn.Unit, out var refreshed))
                {
                    refreshed.SetReaction(true); // the reaction comes back at the unit's own turn start
                }

                _active = turn.Unit;
                foreach (var (id, portrait) in _entries)
                {
                    Highlight(id, portrait);
                }

                break;
            case DamageDealt damage when _entries.TryGetValue(damage.Target, out var hurt):
                hurt.SetHealth(damage.HpAfter);
                break;
            case UnitHealed healed when _entries.TryGetValue(healed.Unit, out var mended):
                mended.SetHealth(healed.HpAfter);
                break;
            case UnitDefeated defeated when _entries.Remove(defeated.Unit, out var gone):
                if (_hovered == defeated.Unit)
                {
                    Unhover(defeated.Unit);
                }

                gone.QueueFree();
                Visible = _entries.Count > 0 || _outside.Count > 0;
                break;
        }
    }

    /// <summary>
    /// Exploring (PROJECT_SPEC §3.15.2): shows <paramref name="party"/> with <paramref name="leader"/>'s frame gold; a click
    /// on a portrait raises <see cref="PortraitClicked"/>.
    /// </summary>
    public void ShowParty(IReadOnlyList<UnitId> party, UnitId leader)
    {
        ArgumentNullException.ThrowIfNull(party);
        if (!_entries.Keys.SequenceEqual(party))
        {
            Build(party);
        }

        _active = leader;
        foreach (var (id, portrait) in _entries)
        {
            Highlight(id, portrait);
        }
    }

    /// <summary>
    /// During a combat (PROJECT_SPEC §3.15.7): the heroes outside it, after the turn order behind an "Exploring" label;
    /// <paramref name="selected"/> (the one being walked) framed gold. Empty hides the strip. A click raises
    /// <see cref="PortraitClicked"/>.
    /// </summary>
    public void ShowOutside(IReadOnlyList<UnitId> heroes, UnitId? selected)
    {
        ArgumentNullException.ThrowIfNull(heroes);
        if (heroes.SequenceEqual(_outsideIds) && selected == _outsideSelected)
        {
            return;
        }

        foreach (var node in _outside)
        {
            node.QueueFree();
        }

        _outside.Clear();
        _outsideIds = [.. heroes];
        _outsideSelected = selected;
        if (heroes.Count > 0)
        {
            var label = new Label { Text = "Exploring:", VerticalAlignment = VerticalAlignment.Center };
            Row.AddChild(label);
            _outside.Add(label);
            foreach (var id in heroes)
            {
                var portrait = CreatePortrait(id);
                var on = id == selected;
                portrait.SetActive(on, on ? PortraitSize * ActiveScale : PortraitSize, ActiveColor);
                Row.AddChild(portrait);
                _outside.Add(portrait);
            }
        }

        Visible = _entries.Count > 0 || _outside.Count > 0;
    }

    private void Build(IReadOnlyList<UnitId> order)
    {
        foreach (var portrait in _entries.Values)
        {
            portrait.QueueFree();
        }

        _entries.Clear();
        _active = null;
        foreach (var id in order)
        {
            var portrait = CreatePortrait(id);
            Highlight(id, portrait);
            Row.AddChild(portrait);
            _entries[id] = portrait;
        }

        foreach (var node in _outside)
        {
            Row.MoveChild(node, -1); // the Exploring strip stays after the turn order
        }

        Visible = _entries.Count > 0 || _outside.Count > 0;
    }

    private TurnPortrait CreatePortrait(UnitId id)
    {
        var unit = _state.GetUnit(id);
        var color = unit.Faction == Faction.Player ? PlayerColor : EnemyColor;
        var portrait = TurnPortrait.Create(
            id, unit.Definition.Name, _portraits.GetValueOrDefault(id), unit.Hp, unit.MaxHp, color);
        portrait.MouseEntered += () => Hover(id, portrait);
        portrait.MouseExited += () => Unhover(id);
        portrait.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                PortraitClicked?.Invoke(id);
            }
        };
        return portrait;
    }

    private void Highlight(UnitId id, TurnPortrait portrait)
    {
        var active = id == _active;
        portrait.SetActive(active, active ? PortraitSize * ActiveScale : PortraitSize, ActiveColor);
    }

    private void Hover(UnitId id, Control portrait)
    {
        _hovered = id;
        PortraitHovered?.Invoke(id, portrait);
    }

    private void Unhover(UnitId id)
    {
        if (_hovered != id)
        {
            return;
        }

        _hovered = null;
        PortraitHovered?.Invoke(null, null);
    }
}
