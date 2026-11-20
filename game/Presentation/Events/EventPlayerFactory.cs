using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Units;
using Godot;

namespace Crpg.Game.Presentation.Events;

/// <summary>Wires the default presenter for every battle event type.</summary>
public static class EventPlayerFactory
{
    /// <summary>An <see cref="EventPlayer"/> covering all events: board animations now, HUD events ignored until M5.</summary>
    public static EventPlayer CreateDefault(Node host, UnitViewRegistry units, GridLayout layout)
    {
        var player = new EventPlayer(host);
        player.Register(new TurnStartedPresenter(units));
        player.Register(new UnitMovedPresenter(units, layout));
        player.Register(new AbilityUsedPresenter(units, layout));
        player.Register(new AttackRolledPresenter(units));
        player.Register(new DamageDealtPresenter(units));
        player.Register(new UnitDefeatedPresenter(units));
        player.Ignore<BattleStarted>();
        player.Ignore<RoundStarted>();
        player.Ignore<TurnEnded>();
        player.Ignore<BattleEnded>();
        return player;
    }
}
