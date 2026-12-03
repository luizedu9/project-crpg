using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Exploration;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The party on the left edge (created in code): a column of hero portraits with HP — no names, to keep it narrow —
/// always shown, in combat or not; below them the chain and formation buttons side by side (exploration encounters,
/// Rulebook §18).
/// The frame tells the state: gold for the selected hero (the leader while exploring, the hero outside a fight that
/// holds the board, else the hero whose turn it is), red in a combat, violet sneaking, blue otherwise; a fallen hero is
/// dimmed. Clicking a portrait raises <see cref="PortraitClicked"/>; hovering raises <see cref="PortraitHovered"/>
/// (the unit popup gives name and stats).
/// </summary>
public partial class PartyPanel : PanelContainer
{
    private const float PortraitSide = 56f;
    private static readonly Color HeroColor = new("5aa2ff");
    private static readonly Color SelectedColor = new("ffcf40");
    private static readonly Color CombatColor = new("e0584f");
    private static readonly Color SneakColor = new("b48cff");

    private readonly Dictionary<UnitId, TurnPortrait> _cards = new();
    private IReadOnlyBattleState _state = null!;
    private UnitId? _selected;
    private UnitId? _hovered;
    private Button _chain = null!;
    private Button _formation = null!;
    private Control _buttons = null!;

    /// <summary>A hero's card was left-clicked.</summary>
    public event Action<UnitId>? PortraitClicked;

    /// <summary>The hovered card's hero and portrait; (null, null) when the mouse leaves.</summary>
    public event Action<UnitId?, Control?>? PortraitHovered;

    /// <summary>The chain button was pressed (link / unlink the party, Rulebook §18).</summary>
    public event Action? ChainToggled;

    /// <summary>The formation button was pressed (line ↔ two abreast, Rulebook §18).</summary>
    public event Action? FormationToggled;

    /// <summary>An empty panel anchored to the top-left corner; <see cref="Initialize"/> fills it.</summary>
    public static PartyPanel Create()
    {
        var panel = new PartyPanel { MouseFilter = MouseFilterEnum.Stop };
        panel.SetAnchorsPreset(LayoutPreset.TopLeft);
        panel.Position = new Vector2(16, 16);
        var style = new StyleBoxFlat { BgColor = new Color(0.06f, 0.07f, 0.1f) };
        style.SetCornerRadiusAll(6);
        style.SetContentMarginAll(8);
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }

    /// <summary>Builds a card for every hero (placement order); <paramref name="portraits"/> by unit (null = initials).</summary>
    public void Initialize(IReadOnlyBattleState state, IReadOnlyDictionary<UnitId, Texture2D?> portraits)
    {
        _state = state;
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 6);
        AddChild(column);
        foreach (var hero in state.Units.Where(u => u.Faction == Faction.Player && !u.IsObject))
        {
            var portrait = Card(hero, portraits.GetValueOrDefault(hero.Id));
            column.AddChild(portrait);
            _cards[hero.Id] = portrait;
        }

        var buttons = new HBoxContainer { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        buttons.AddThemeConstantOverride("separation", 6);
        _chain = PartyButton(() => ChainToggled?.Invoke());
        _formation = PartyButton(() => FormationToggled?.Invoke());
        buttons.AddChild(_chain);
        buttons.AddChild(_formation);
        column.AddChild(buttons);
        _buttons = buttons;
        Refresh();
    }

    /// <summary>
    /// Frames <paramref name="hero"/> gold (null: the hero whose combat turn it is, if any) and refreshes the cards.
    /// </summary>
    public void SetSelected(UnitId? hero)
    {
        _selected = hero;
        Refresh();
    }

    /// <summary>
    /// Shows the chain (linked / broken) and formation (line / 2×2) buttons below the cards (exploration encounters;
    /// hidden until the first call). Disabled during a combat; the formation also while unlinked.
    /// </summary>
    public void SetPartyControls(bool enabled, bool linked, PartyFormation formation)
    {
        _buttons.Visible = true;
        _chain.Icon = linked ? PartyIcons.Chain : PartyIcons.BrokenChain;
        _chain.TooltipText = !enabled ? "Party links are fixed during a combat"
            : linked ? "Linked: the party walks together. Click to let each hero walk alone."
            : "Unlinked: pick a hero to walk it alone. Click to link the party behind the selected hero.";
        _chain.Disabled = !enabled;
        _formation.Icon = formation == PartyFormation.Line ? PartyIcons.Line : PartyIcons.Box;
        _formation.TooltipText = formation == PartyFormation.Line
            ? "Formation: single file. Click to walk two abreast."
            : "Formation: two abreast. Click to walk in single file.";
        _formation.Disabled = !enabled || !linked;
    }

    /// <summary>Updates HP as damage and healing play; any other change of fight, turn or stealth refreshes the cards.</summary>
    public void OnBattleEvent(IBattleEvent battleEvent)
    {
        switch (battleEvent)
        {
            case DamageDealt damage when _cards.TryGetValue(damage.Target, out var hurt):
                hurt.SetHealth(damage.HpAfter);
                break;
            case UnitHealed healed when _cards.TryGetValue(healed.Unit, out var mended):
                mended.SetHealth(healed.HpAfter);
                break;
            case UnitDefeated or TurnStarted or CombatStarted or CombatJoined or ExplorationStarted or SneakChanged
                or BattleStarted or UnitDowned or UnitUnconscious or UnitGotUp:
                Refresh();
                break;
        }
    }

    /// <summary>Redraws every portrait from the state: HP, frame color, a Downed or Unconscious hero dimmed.</summary>
    public void Refresh()
    {
        if (_state is null)
        {
            return;
        }

        var fighting = _state.Phase == BattlePhase.InProgress;
        var gold = _selected is { } chosen && _state.GetUnit(chosen).IsAlive ? chosen
            : _state.ActiveUnit is { } acting && _cards.ContainsKey(acting) ? acting
            : (UnitId?)null;
        foreach (var (id, portrait) in _cards)
        {
            var hero = _state.GetUnit(id);
            var inFight = fighting && _state.IsCombatant(id);
            portrait.SetHealth(hero.Hp);
            portrait.SetFactionColor(inFight ? CombatColor : hero.IsSneaking ? SneakColor : HeroColor);
            portrait.SetActive(id == gold, PortraitSide, SelectedColor);
            portrait.SetReactionVisible(inFight);
            portrait.Modulate = hero.IsAlive ? Colors.White : new Color(1, 1, 1, 0.45f);
        }
    }

    private TurnPortrait Card(Unit hero, Texture2D? picture)
    {
        var portrait = TurnPortrait.Create(hero.Id, hero.Definition.Name, picture, hero.Hp, hero.MaxHp, HeroColor);
        portrait.MouseFilter = MouseFilterEnum.Stop;
        portrait.MouseDefaultCursorShape = CursorShape.PointingHand;
        portrait.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        var id = hero.Id;
        portrait.MouseEntered += () =>
        {
            _hovered = id;
            PortraitHovered?.Invoke(id, portrait);
        };
        portrait.MouseExited += () =>
        {
            if (_hovered == id)
            {
                _hovered = null;
                PortraitHovered?.Invoke(null, null);
            }
        };
        portrait.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                PortraitClicked?.Invoke(id);
            }
        };
        return portrait;
    }

    private static Button PartyButton(Action pressed)
    {
        var button = new Button
        {
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(36, 36),
            IconAlignment = HorizontalAlignment.Center,
            TextureFilter = TextureFilterEnum.Nearest,
        };
        button.Pressed += pressed;
        return button;
    }
}
