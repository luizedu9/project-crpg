using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Units;
using Crpg.Game.Presentation.Events;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The dice HUD at the bottom of the screen, just above the action bar: presents every <see cref="DiceRolled"/> as a <see cref="DiceCard"/> (roll, land,
/// hold), blocking the event player so the board waits. Initiative rolls all tumble at once and land together (one roll
/// time and one hold for the whole battle start). Rolls of one action line up left to right (to hit, then
/// damage); an area's one d20 and damage roll show once (repeats for later units are skipped); the row clears when the next action starts or after <see cref="LingerSeconds"/> without a roll. Space while
/// a card rolls skips to its result; with <see cref="DiceAdvance.WaitForKey"/> each landed card waits for Space.
/// </summary>
public partial class DiceTray : Control, IEventPresenter<DiceRolled>
{
    private const double SkippedHoldSeconds = 0.25;
    private const double FadeSeconds = 0.25;
    private const float BarGap = 12f; // between the dice and the action bar's top
    private float _barSpace = 130f; // from the screen's bottom edge up to the action bar's top; grows if the bar is taller

    private IReadOnlyBattleState _state = null!;
    private UnitId? _lastRoller;
    private HFlowContainer _row = null!;
    private bool _busy;
    private bool _skip;
    private double _idle = -1; // seconds since the last card finished; −1 = nothing showing
    private Tween? _fade;
    private readonly List<DiceCard> _rolling = []; // started, not landed yet (initiative waits for the whole batch)

    /// <summary>Move on by itself or wait for Space after each card.</summary>
    [Export] public DiceAdvance Advance { get; set; } = DiceAdvance.Automatic;

    /// <summary>How long the dice tumble.</summary>
    [Export] public double RollSeconds { get; set; } = 0.6;

    /// <summary>How long a landed card holds before the next event plays.</summary>
    [Export] public double HoldSeconds { get; set; } = 0.8;

    /// <summary>How long the cards stay after the last roll when no new action clears them.</summary>
    [Export] public double LingerSeconds { get; set; } = 1.2;

    /// <summary>Roll purposes not shown (bit = <see cref="RollPurpose"/> value).</summary>
    [Export(PropertyHint.Flags, "Initiative,Attack,Damage,Collision Damage,Overload Damage,Healing,Mana Restore")]
    public int HiddenPurposes { get; set; }

    /// <summary>Optional die art by number of sides (4, 6, 8, 10, 12, 20); missing sides use the placeholder shape.</summary>
    [Export] public Godot.Collections.Dictionary<int, Texture2D> DieTextures { get; set; } = new();

    /// <summary>Gives the tray read access for unit names.</summary>
    public void Initialize(IReadOnlyBattleState state) => _state = state;

    /// <summary>
    /// The bar the dice sit on (the action bar). Its space stays reserved while it is hidden, so the dice never move
    /// when it appears.
    /// </summary>
    public Control? Below { get; set; }

    /// <summary>True when rolls for <paramref name="purpose"/> are shown.</summary>
    public bool Shows(RollPurpose purpose) => (HiddenPurposes & (1 << (int)purpose)) == 0;

    /// <summary>
    /// Clears the row when a new action starts (feed from <c>EventPlayer.EventStarting</c>); rolls inside one action
    /// (to hit → damage) stay side by side.
    /// </summary>
    public void OnBattleEvent(IBattleEvent battleEvent)
    {
        if (battleEvent is InitiativeRolling rolling)
        {
            _lastRoller = rolling.Rollers.Count > 0 ? rolling.Rollers[^1] : null;
        }

        if (battleEvent is AbilityUsed or ItemUsed or UnitMoved or TurnStarted or ItemEquipped or ItemUnequipped
            or BattleStarted or BattleEnded)
        {
            Clear();
        }
    }

    /// <inheritdoc />
    public async Task PresentAsync(DiceRolled battleEvent)
    {
        ArgumentNullException.ThrowIfNull(battleEvent);
        if (!Shows(battleEvent.Purpose) || battleEvent.Repeat)
        {
            return; // an area's roll again for a later unit: its card is already on the tray (Rulebook §4.7)
        }

        StopFade();
        Visible = true;
        Modulate = Colors.White;
        _idle = -1;
        var subtitle = DiceRollText.Subtitle(battleEvent, id => _state.GetUnit(id).Definition.Name);
        var card = DiceCard.Create(battleEvent, subtitle, sides => DieTextures.TryGetValue(sides, out var t) ? t : null);
        _row.AddChild(card);
        card.StartRolling();
        _rolling.Add(card);
        if (battleEvent.Purpose == RollPurpose.Initiative && !IsLastInitiativeRoll(battleEvent))
        {
            return; // initiative: every unit's dice tumble together; the last unit's roll lands them all
        }

        _busy = true;
        _skip = false;
        await WaitAsync(RollSeconds);
        foreach (var rolled in _rolling)
        {
            rolled.Land();
        }

        _rolling.Clear();
        if (WaitsForKey)
        {
            _skip = false;
            card.ShowHint("Space ▸");
            await WaitAsync(double.PositiveInfinity);
            card.HideHint();
        }
        else
        {
            await WaitAsync(_skip ? SkippedHoldSeconds : HoldSeconds, skippable: !_skip);
        }

        _busy = false;
        _idle = 0;
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _row = new HFlowContainer
        {
            Alignment = FlowContainer.AlignmentMode.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            AnchorLeft = 0.1f,
            AnchorRight = 0.9f,
            AnchorTop = 1f,
            AnchorBottom = 1f,
            GrowVertical = GrowDirection.Begin, // more cards wrap upward, away from the bar
        };
        _row.AddThemeConstantOverride("h_separation", 16);
        _row.AddThemeConstantOverride("v_separation", 12);
        AddChild(_row);
        Visible = false;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (Visible)
        {
            PlaceRow();
        }

        if (_idle < 0)
        {
            return;
        }

        _idle += delta;
        if (_idle >= LingerSeconds)
        {
            _idle = -1;
            _fade = CreateTween();
            _fade.TweenProperty(this, "modulate:a", 0f, FadeSeconds);
            _fade.TweenCallback(Callable.From(Clear));
        }
    }

    /// <summary>
    /// Keeps the row's bottom edge a fixed height above the screen's bottom: the action bar's space, shown or not. A
    /// taller bar than reserved raises it for good (never back down), so the dice don't bob between turns.
    /// </summary>
    private void PlaceRow()
    {
        var screenBottom = GetViewportRect().Size.Y;
        if (Below is { Visible: true } bar)
        {
            _barSpace = Math.Max(_barSpace, screenBottom - bar.GetGlobalRect().Position.Y);
        }

        _row.OffsetTop = 0;
        _row.OffsetBottom = screenBottom - _barSpace - BarGap - GetGlobalRect().End.Y;
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!_busy || _skip)
        {
            return;
        }

        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Space })
        {
            _skip = true;
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>
    /// The last roller announced by <see cref="InitiativeRolling"/> ends the batch (a battle, a combat's start, enemies
    /// joining); without one, the last unit in <c>Units</c> (Rulebook §5).
    /// </summary>
    private bool IsLastInitiativeRoll(DiceRolled roll) => _lastRoller is { } last
        ? last == roll.Roller
        : _state.Units.Count == 0 || _state.Units[^1].Id == roll.Roller;

    /// <summary>Waiting for a key needs a player; headless runs always move on by themselves.</summary>
    private bool WaitsForKey => Advance == DiceAdvance.WaitForKey && DisplayServer.GetName() != "headless";

    private void Clear()
    {
        StopFade();
        _idle = -1;
        _rolling.Clear();
        foreach (var child in _row.GetChildren())
        {
            _row.RemoveChild(child);
            child.QueueFree();
        }

        Visible = false;
        Modulate = Colors.White;
    }

    private void StopFade()
    {
        _fade?.Kill();
        _fade = null;
    }

    /// <summary>Waits <paramref name="seconds"/> of game time, or until a skip when <paramref name="skippable"/>.</summary>
    private async Task WaitAsync(double seconds, bool skippable = true)
    {
        var elapsed = 0.0;
        while (elapsed < seconds && !(skippable && _skip))
        {
            if (!IsInstanceValid(this) || !IsInsideTree())
            {
                return; // the scene was left or reloaded mid-roll (a map exit, the menu, a restart)
            }

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            elapsed += GetProcessDeltaTime();
        }
    }
}
