using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Root of the battle HUD (screen space): action bar, tooltip, turn order, unit panel, combat log, reaction prompt, end
/// screen.
/// </summary>
public partial class Hud : CanvasLayer
{
    private const float PopupGap = 8f;
    private IReadOnlyBattleState _state = null!;
    private UnitId? _hovered;
    private Control? _hoveredPortrait;
    private IReadOnlyDictionary<string, Texture2D?> _abilityIcons = new Dictionary<string, Texture2D?>();
    private ConfirmationDialog _leaveDialog = null!;

    /// <summary>
    /// The player chose to go back to the main menu: from the Menu button (after confirming) or the end screen.
    /// </summary>
    [Signal] public delegate void MainMenuRequestedEventHandler();

    /// <summary>The bottom action bar.</summary>
    [Export] public ActionBar ActionBar { get; set; } = null!;

    /// <summary>The hover tooltip.</summary>
    [Export] public TargetTooltip Tooltip { get; set; } = null!;

    /// <summary>Initiative order across the top, as portraits.</summary>
    [Export] public TurnOrderBar TurnOrderBar { get; set; } = null!;

    /// <summary>Full stats of the unit whose turn-order portrait is hovered (a popup under the portrait).</summary>
    [Export] public UnitPanel UnitPanel { get; set; } = null!;

    /// <summary>Battle log.</summary>
    [Export] public CombatLog CombatLog { get; set; } = null!;

    /// <summary>Victory/defeat overlay.</summary>
    [Export] public EndScreen EndScreen { get; set; } = null!;

    /// <summary>The acting hero's inventory (opened with I on the player's turn).</summary>
    [Export] public InventoryPanel Inventory { get; set; } = null!;

    /// <summary>The dice HUD in the screen center (also the <see cref="DiceRolled"/> presenter).</summary>
    [Export] public DiceTray DiceTray { get; set; } = null!;

    /// <summary>The top-right gear button: opens the menu of Save game, Load game (campaign) and Main menu.</summary>
    [Export] public Button MenuButton { get; set; } = null!;

    /// <summary>The reaction question (created in code; shown by <see cref="AskReactionAsync"/>).</summary>
    public ReactionPrompt ReactionPrompt { get; } = ReactionPrompt.Create();

    /// <summary>The after-victory loot window (created in code; Rulebook §8.6).</summary>
    public LootPanel Loot { get; } = LootPanel.Create();

    /// <summary>The talk with a vendor and its wares (created in code; Rulebook §8.7).</summary>
    public ShopPanel Shop { get; } = ShopPanel.Create();

    /// <summary>Trading between heroes outside combat (created in code; Rulebook §8.1).</summary>
    public TradePanel Trade { get; } = TradePanel.Create();

    /// <summary>The heroes on the left edge with the party buttons (created in code; Rulebook §18).</summary>
    public PartyPanel Party { get; } = PartyPanel.Create();

    /// <summary>A sign's text or a campaign message (created in code; Rulebook §18).</summary>
    public NoticePanel Notice { get; } = NoticePanel.Create();

    /// <summary>The menu opened by clicking a fallen ally: aid in combat, a Rousing Draught outside it (Rulebook §3.3).</summary>
    public AidMenu Aid { get; } = AidMenu.Create();

    /// <summary>The save / load window (created in code; PROJECT_SPEC §4.11).</summary>
    public SaveLoadPanel SaveLoad { get; } = SaveLoadPanel.Create();

    private readonly PopupMenu _gearMenu = new();
    private Action? _openSave;
    private Action? _openLoad;

    /// <summary>
    /// Gives the HUD read access for names and stats, each unit's turn-order portrait (null = initials) and the spell
    /// icons by ability id (the reaction prompt shows them).
    /// </summary>
    public void Initialize(
        IReadOnlyBattleState state,
        IReadOnlyDictionary<UnitId, Texture2D?> portraits,
        IReadOnlyDictionary<string, Texture2D?> abilityIcons)
    {
        _state = state;
        _abilityIcons = abilityIcons;
        GetNode<Control>("Root").AddChild(ReactionPrompt);
        GetNode<Control>("Root").AddChild(Loot);
        GetNode<Control>("Root").AddChild(Shop);
        GetNode<Control>("Root").AddChild(Trade);
        GetNode<Control>("Root").AddChild(Notice);
        GetNode<Control>("Root").AddChild(Party);
        GetNode<Control>("Root").AddChild(Aid);
        GetNode<Control>("Root").AddChild(SaveLoad);
        GetNode<Control>("Root").MoveChild(Party, 0); // under the popups and windows
        Party.Initialize(state, portraits);
        Party.PortraitHovered += OnPortraitHovered;
        TurnOrderBar.Initialize(state, portraits);
        TurnOrderBar.PortraitHovered += OnPortraitHovered;
        DiceTray.Initialize(state);
        _leaveDialog = new ConfirmationDialog
        {
            Title = "Main menu",
            DialogText = "Leave this battle and return to the main menu?\nThe battle's progress is lost.",
            OkButtonText = "Leave",
            CancelButtonText = "Stay",
        };
        AddChild(_leaveDialog);
        _leaveDialog.Confirmed += () => EmitSignal(SignalName.MainMenuRequested);
        _gearMenu.AddThemeFontSizeOverride("font_size", 20);
        AddChild(_gearMenu);
        BuildGearMenu();
        _gearMenu.IdPressed += OnGearItem;
        MenuButton.Pressed += OpenGearMenu;
        EndScreen.MainMenuRequested += () => EmitSignal(SignalName.MainMenuRequested);
    }

    /// <summary>
    /// Adds Save game and Load game to the gear menu (campaign only, PROJECT_SPEC §4.11): each opens
    /// <see cref="SaveLoad"/> with <paramref name="rows"/> (true = saving); a slot's button calls <paramref name="save"/>
    /// or <paramref name="load"/>, which return why they failed or null.
    /// </summary>
    public void EnableSaving(
        Func<bool, IReadOnlyList<SlotRow>> rows, Func<string, string?> save, Func<string, string?> load)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _openSave = () => SaveLoad.Open("Save game", "Save", rows(true), save);
        _openLoad = () => SaveLoad.Open("Load game", "Load", rows(false), load);
        BuildGearMenu();
    }

    private const int SaveItem = 0;
    private const int LoadItem = 1;
    private const int MainMenuItem = 2;

    /// <summary>The gear menu's items: Save game and Load game (when saving is on), then Main menu.</summary>
    private void BuildGearMenu()
    {
        _gearMenu.Clear();
        if (_openSave is not null)
        {
            _gearMenu.AddItem("Save game", SaveItem);
            _gearMenu.AddItem("Load game", LoadItem);
            _gearMenu.AddSeparator();
        }

        _gearMenu.AddItem("Main menu", MainMenuItem);
    }

    /// <summary>Opens the gear menu under the gear button, right-aligned with it.</summary>
    private void OpenGearMenu()
    {
        var rect = MenuButton.GetGlobalRect();
        var size = _gearMenu.GetContentsMinimumSize();
        _gearMenu.Popup(new Rect2I(
            (int)(rect.End.X - size.X), (int)(rect.End.Y + PopupGap), (int)size.X, (int)size.Y));
    }

    private void OnGearItem(long id)
    {
        switch (id)
        {
            case SaveItem:
                _openSave?.Invoke();
                break;
            case LoadItem:
                _openLoad?.Invoke();
                break;
            case MainMenuItem:
                _leaveDialog.PopupCentered();
                break;
        }
    }

    /// <summary>Feeds an event as it starts presenting (subscribe to <c>EventPlayer.EventStarting</c>).</summary>
    public void OnBattleEvent(IBattleEvent battleEvent)
    {
        TurnOrderBar.OnBattleEvent(battleEvent);
        Party.OnBattleEvent(battleEvent);
        DiceTray.OnBattleEvent(battleEvent);
        if (CombatLogText.Describe(battleEvent, _state) is { } line)
        {
            CombatLog.Append(line);
        }
    }

    /// <summary>
    /// Asks the player which heroes react to the moment <paramref name="group"/> offers (Rulebook §6.1): one column per hero,
    /// at most one reaction each; completes with the offers taken (empty = none). The action bar is hidden meanwhile (no
    /// command is being requested).
    /// </summary>
    public Task<IReadOnlyList<PendingReaction>> AskReactionsAsync(ReactionGroup group)
    {
        ArgumentNullException.ThrowIfNull(group);
        ActionBar.SetInteractive(false);
        Tooltip.HideText();
        return ReactionPrompt.AskAsync(
            ReactionText.Title(group, _state),
            ReactionText.Trigger(group, _state),
            group,
            id => _state.GetUnit(id).Definition.Name,
            offer => ReactionText.Use(offer, _state),
            offer => offer.Trigger == ReactionTrigger.OpportunityAttack
                ? ActionBar.OpportunityAttackIcon
                : _abilityIcons.GetValueOrDefault(offer.Ability.Value));
    }

    /// <summary>Refreshes the hovered unit's popup after a presentation finishes.</summary>
    public void RefreshUnitInfo()
    {
        Party.Refresh();
        if (_hovered is { } id && _hoveredPortrait is not null)
        {
            ShowPopup(id, _hoveredPortrait);
        }
    }

    /// <summary>Disables play controls and shows the end screen.</summary>
    public void ShowResult(bool victory, int round)
    {
        ActionBar.SetInteractive(false);
        Tooltip.HideText();
        Inventory.Close();
        Loot.Close();
        Shop.Close();
        Trade.Close();
        Notice.Close();
        _hovered = null;
        _hoveredPortrait = null;
        UnitPanel.ShowUnit(null);
        MenuButton.Visible = false;
        SaveLoad.Close();
        _gearMenu.Hide();

        EndScreen.ShowResult(victory, round);
    }

    private void OnPortraitHovered(UnitId? id, Control? portrait)
    {
        _hovered = id;
        _hoveredPortrait = portrait;
        if (id is { } unit && portrait is not null && !EndScreen.Visible)
        {
            ShowPopup(unit, portrait);
        }
        else
        {
            UnitPanel.ShowUnit(null);
        }
    }

    /// <summary>
    /// Shows <paramref name="id"/>'s stats just below a turn-order <paramref name="portrait"/>, or to the right of the
    /// party panel for a party card; kept inside the screen.
    /// </summary>
    private void ShowPopup(UnitId id, Control portrait)
    {
        UnitPanel.ShowUnit(_state.GetUnit(id), isActive: _state.ActiveUnit == id);
        UnitPanel.ResetSize();
        var rect = portrait.GetGlobalRect();
        var screen = UnitPanel.GetViewportRect().Size;
        var maxX = Mathf.Max(PopupGap, screen.X - UnitPanel.Size.X - PopupGap);
        var maxY = Mathf.Max(PopupGap, screen.Y - UnitPanel.Size.Y - PopupGap);
        UnitPanel.GlobalPosition = Party.IsAncestorOf(portrait)
            ? new Vector2(
                Mathf.Clamp(Party.GetGlobalRect().End.X + PopupGap, PopupGap, maxX),
                Mathf.Clamp(rect.Position.Y, PopupGap, maxY))
            : new Vector2(Mathf.Clamp(rect.Position.X, PopupGap, maxX), rect.End.Y + PopupGap);
    }
}
