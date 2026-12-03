using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The combat's initiative order across the top center (PROJECT_SPEC §3.4) as portraits with HP, driven by battle events;
/// ally and enemy frames differ and the acting unit's frame is gold and larger. Shown only while a combat runs: hidden
/// until <see cref="BattleStarted"/> gives the order, on <see cref="ExplorationStarted"/> and when no entries are left.
/// The heroes themselves are always listed on the left by <see cref="PartyPanel"/>. Hovering a portrait raises
/// <see cref="PortraitHovered"/>, a click <see cref="PortraitClicked"/>.
/// </summary>
public partial class TurnOrderBar : PanelContainer
{
    private readonly Dictionary<UnitId, TurnPortrait> _entries = new();
    private IReadOnlyBattleState _state = null!;
    private IReadOnlyDictionary<UnitId, Texture2D?> _portraits = new Dictionary<UnitId, Texture2D?>();
    private UnitId? _active;
    private UnitId? _hovered;

    /// <summary>Raised with the hovered portrait (its unit and control), and with null when the mouse leaves it.</summary>
    public event Action<UnitId?, Control?>? PortraitHovered;

    /// <summary>Raised with the portrait's unit on a left click (the camera centers on it).</summary>
    public event Action<UnitId>? PortraitClicked;

    /// <summary>Container the portraits are created in.</summary>
    [Export] public HBoxContainer Row { get; set; } = null!;

    /// <summary>Frame color of player portraits.</summary>
    [Export] public Color PlayerColor { get; set; } = new("5aa2ff");

    /// <summary>Frame color of enemy portraits.</summary>
    [Export] public Color EnemyColor { get; set; } = new("e0584f");

    /// <summary>Frame color of the acting unit's portrait.</summary>
    [Export] public Color ActiveColor { get; set; } = new("ffcf40");

    /// <summary>Side of a portrait's picture, in pixels.</summary>
    [Export] public float PortraitSize { get; set; } = 48f;

    /// <summary>How much larger the acting unit's portrait is.</summary>
    [Export] public float ActiveScale { get; set; } = 1.25f;

    /// <summary>Read access for names and HP; <paramref name="portraits"/> by unit (null = initials).</summary>
    public void Initialize(IReadOnlyBattleState state, IReadOnlyDictionary<UnitId, Texture2D?> portraits)
    {
        _state = state;
        _portraits = portraits;
    }

    /// <inheritdoc />
    public override void _Ready() => Visible = false;

    /// <summary>
    /// Rebuilds on <see cref="BattleStarted"/> and <see cref="CombatJoined"/>, clears on <see cref="ExplorationStarted"/>,
    /// highlights on <see cref="TurnStarted"/>, updates HP on <see cref="DamageDealt"/> / <see cref="UnitHealed"/>,
    /// removes on <see cref="UnitDefeated"/> and <see cref="UnitUnconscious"/>.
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
                Build([]); // no combat: the bar hides; the party stays on the left (PartyPanel)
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
            case UnitDefeated defeated:
                RemoveEntry(defeated.Unit);
                break;
            case UnitUnconscious fell: // an Unconscious hero leaves the turn order (Rulebook §3.3)
                RemoveEntry(fell.Unit);
                break;
        }
    }

    private void RemoveEntry(UnitId unit)
    {
        if (!_entries.Remove(unit, out var gone))
        {
            return;
        }

        if (_hovered == unit)
        {
            Unhover(unit);
        }

        gone.QueueFree();
        Visible = _entries.Count > 0;
    }

    private void Build(IReadOnlyList<UnitId> order)
    {
        foreach (var portrait in _entries.Values)
        {
            portrait.QueueFree();
        }

        if (_hovered is { } hovered && !order.Contains(hovered))
        {
            Unhover(hovered);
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

        Visible = _entries.Count > 0;
    }

    private TurnPortrait CreatePortrait(UnitId id)
    {
        var unit = _state.GetUnit(id);
        var color = unit.Faction == Faction.Player ? PlayerColor : EnemyColor;
        var portrait = TurnPortrait.Create(
            id, unit.Definition.Name, _portraits.GetValueOrDefault(id), unit.Hp, unit.MaxHp, color);
        portrait.MouseEntered += () => Hover(id, portrait);
        portrait.MouseExited += () => Unhover(id);
        portrait.MouseFilter = MouseFilterEnum.Stop;
        portrait.MouseDefaultCursorShape = CursorShape.PointingHand;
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
