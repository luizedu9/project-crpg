using Crpg.Core.Battle.Events;
using Crpg.Core.Magic;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;
using Godot;

namespace Crpg.Game.Presentation.Events;

/// <summary>Wires the default presenter for every battle event type.</summary>
public static class EventPlayerFactory
{
    /// <summary>
    /// An <see cref="EventPlayer"/> covering all events. Events with nothing to animate on the board are ignored here;
    /// the HUD reacts to them through <see cref="EventPlayer.EventStarting"/>.
    /// </summary>
    public static EventPlayer CreateDefault(
        Node host,
        UnitViewRegistry units,
        GridLayout layout,
        FeedbackLayer feedback,
        ItemSprites itemSprites,
        MagicRules magic)
    {
        var player = new EventPlayer(host);
        player.Register(new TurnStartedPresenter(units));
        player.Register(new ItemEquippedPresenter(units, itemSprites));
        player.Register(new ItemUnequippedPresenter(units));
        player.Register(new ItemConsumedPresenter(units));
        player.Register(new UnitMovedPresenter(units, layout));
        player.Register(new AbilityUsedPresenter(units, layout, feedback));
        player.Register(new AttackRolledPresenter(units, feedback));
        player.Register(new DamageDealtPresenter(units, feedback));
        player.Register(new UnitDefeatedPresenter(units));
        player.Register(new UnitPushedPresenter(units, layout, feedback));
        player.Register(new ResourceChangedPresenter(units, feedback, magic));
        player.Register(new ConditionAppliedPresenter(units, feedback));
        player.Register(new ConditionRemovedPresenter(units, feedback));
        player.Ignore<BattleStarted>();
        player.Ignore<RoundStarted>();
        player.Ignore<TurnEnded>();
        player.Ignore<BattleEnded>();
        return player;
    }
}
