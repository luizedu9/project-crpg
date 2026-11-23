using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Godot;

namespace Crpg.Game.UI;

/// <summary>Root of the battle HUD (screen space): action bar, tooltip, turn order, unit panel, combat log, end screen.</summary>
public partial class Hud : CanvasLayer
{
    private IReadOnlyBattleState _state = null!;

    /// <summary>The bottom action bar.</summary>
    [Export] public ActionBar ActionBar { get; set; } = null!;

    /// <summary>The hover tooltip.</summary>
    [Export] public TargetTooltip Tooltip { get; set; } = null!;

    /// <summary>Initiative order across the top.</summary>
    [Export] public TurnOrderBar TurnOrderBar { get; set; } = null!;

    /// <summary>Acting unit's stats.</summary>
    [Export] public UnitPanel UnitPanel { get; set; } = null!;

    /// <summary>Battle log.</summary>
    [Export] public CombatLog CombatLog { get; set; } = null!;

    /// <summary>Victory/defeat overlay.</summary>
    [Export] public EndScreen EndScreen { get; set; } = null!;

    /// <summary>The acting hero's inventory (opened with I on the player's turn).</summary>
    [Export] public InventoryPanel Inventory { get; set; } = null!;

    /// <summary>The dice HUD in the screen center (also the <see cref="DiceRolled"/> presenter).</summary>
    [Export] public DiceTray DiceTray { get; set; } = null!;

    /// <summary>Gives the HUD read access for names and stats.</summary>
    public void Initialize(IReadOnlyBattleState state)
    {
        _state = state;
        TurnOrderBar.Initialize(state);
        DiceTray.Initialize(state);
    }

    /// <summary>Feeds an event as it starts presenting (subscribe to <c>EventPlayer.EventStarting</c>).</summary>
    public void OnBattleEvent(IBattleEvent battleEvent)
    {
        TurnOrderBar.OnBattleEvent(battleEvent);
        DiceTray.OnBattleEvent(battleEvent);
        if (CombatLogText.Describe(battleEvent, _state) is { } line)
        {
            CombatLog.Append(line);
        }
    }

    /// <summary>Shows the acting unit after a presentation finishes (hidden when the battle is over).</summary>
    public void RefreshActiveUnit() =>
        UnitPanel.ShowUnit(_state.ActiveUnit is { } id ? _state.GetUnit(id) : null);

    /// <summary>Disables play controls and shows the end screen.</summary>
    public void ShowResult(bool victory, int round)
    {
        ActionBar.SetInteractive(false);
        Tooltip.HideText();
        Inventory.Close();
        UnitPanel.ShowUnit(null);
        EndScreen.ShowResult(victory, round);
    }
}
