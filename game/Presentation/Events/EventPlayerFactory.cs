using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Units;
using Godot;

namespace Crpg.Game.Presentation.Events;

/// <summary>Wires the default presenter for every battle event type.</summary>
public static class EventPlayerFactory
{
    /// <summary>
    /// An <see cref="EventPlayer"/> covering all events on <paramref name="board"/>. Events with nothing to animate on the
    /// board are ignored here; the HUD reacts to them through <see cref="EventPlayer.EventStarting"/>.
    /// <paramref name="dice"/> presents <see cref="DiceRolled"/> (the HUD's dice tray); null ignores rolls.
    /// </summary>
    public static EventPlayer CreateDefault(
        Node host,
        BoardView board,
        IReadOnlyBattleState state,
        ItemSprites itemSprites,
        IEventPresenter<DiceRolled>? dice = null)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(state);
        var units = board.Units;
        var layout = board.Layout;
        var feedback = board.Feedback;
        var magic = state.Rules.Magic;
        var player = new EventPlayer(host);
        player.Register(new TurnStartedPresenter(units));
        player.Register(new ItemEquippedPresenter(units, itemSprites));
        player.Register(new ItemUnequippedPresenter(units));
        player.Register(new ItemConsumedPresenter(units));
        player.Register(new UnitMovedPresenter(units, layout));
        player.Register(new AbilityUsedPresenter(units, layout, feedback));
        player.Register(new AttackRolledPresenter(units, feedback));
        player.Register(new DamageDealtPresenter(units, feedback));
        player.Register(new UnitHealedPresenter(units, feedback));
        player.Register(new HpSpentPresenter(units, feedback));
        player.Register(new UnitDefeatedPresenter(units));
        player.Register(new UnitDownedPresenter(units, feedback));
        player.Register(new LevelReachedPresenter(units, feedback));
        player.Register(new BleedingChangedPresenter(units, feedback));
        player.Register(new UnitStabilizedPresenter(units, feedback));
        player.Register(new UnitUnconsciousPresenter(units, feedback));
        player.Register(new UnitGotUpPresenter(units, layout, feedback));
        player.Register(new UnitPushedPresenter(units, layout, feedback));
        var roundEnd = new RoundEndSummary();
        var summary = new RoundEndSummaryPresenter(roundEnd, units, feedback);
        player.Register(new ResourceChangedPresenter(units, feedback, magic, roundEnd));
        player.Register<RoundStarted>(summary);
        player.Register<BattleEnded>(summary);
        player.Register(new ConditionAppliedPresenter(units, feedback));
        player.Register(new OpportunityAttackMadePresenter(units, feedback));
        player.Register(new ReactionUsedPresenter(units, feedback, state));
        player.Register(new AttackDeflectedPresenter(units, feedback));
        player.Register(new DamageAbsorbedPresenter(units, feedback));
        player.Register(new MovePointsGainedPresenter(units, feedback));
        player.Register(new ConditionRemovedPresenter(units, feedback));
        player.Register(new LightningJumpedPresenter(units, feedback));
        player.Register(new ObjectCreatedPresenter(board, state, magic));
        player.Register(new ObjectMeltedPresenter(units, feedback));
        player.Register(new GroundChangedPresenter(board.Ground, layout, feedback));
        player.Register(new AreaEffectChangedPresenter(board.Ground, layout, feedback));
        player.Register(new UnitsWalkedPresenter(units, layout));
        player.Register(new UnitTurnedPresenter(units));
        var alarm = new CombatStartedPresenter(units, feedback, player.PauseAsync);
        player.Register<CombatStarted>(alarm);
        player.Register<CombatJoined>(alarm);
        player.Ignore<ExplorationStarted>();
        player.Ignore<SneakChanged>(); // the crouch is redrawn from the state after presenting (Rulebook §18)
        player.Ignore<PartyArrived>(); // the board is built with the party already on its entry (Rulebook §18)
        player.Ignore<DefenseRaised>(); // the combat log tells it; the roll's Defense shows it
        player.Ignore<ReactionLost>();
        player.Ignore<MovementAnchored>(); // the combat log tells it; the unit doesn't move
        player.Ignore<AttackMiraged>(); // the combat log tells it; the roll that follows shows the outcome
        player.Ignore<InitiativeRolling>(); // the dice tray reads it through EventStarting
        player.Ignore<CombatEnded>();
        player.Ignore<BattleStarted>();
        player.Ignore<TurnEnded>();
        player.Ignore<ItemUsed>();
        player.Ignore<ReagentSpent>(); // the combat log and the inventory tell them (Rulebook §8.5)
        player.Ignore<ReagentGained>();
        player.Ignore<ItemsDropped>(); // the drop markers show them (Rulebook §8.6), drawn after each presentation
        player.Ignore<DropCollected>(); // the combat log and the loot window tell them
        player.Ignore<ItemBought>(); // the combat log and the shop window tell them (Rulebook §8.7)
        player.Ignore<ItemGiven>(); // the combat log and the trade window tell them (Rulebook §8.1)
        player.Ignore<GoldGiven>();
        player.Ignore<ExperienceGained>(); // the combat log and the unit sheet tell it (Rulebook §3.4)
        player.Ignore<FieldRest>(); // the heals and mana that follow float over the heroes
        if (dice is null)
        {
            player.Ignore<DiceRolled>();
        }
        else
        {
            player.Register(dice);
        }

        return player;
    }
}
