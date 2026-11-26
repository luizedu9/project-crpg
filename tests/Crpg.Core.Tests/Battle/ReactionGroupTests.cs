using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Reactions offered at one moment are asked together: one per reactor, each spell once (Rulebook §6.1).</summary>
public sealed class ReactionGroupTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    /// <summary>
    /// 'M' knows Accelerate Shot and Thermal Tip and walks 4 cells (2 kinetic after decay); 'T' knows Thermal Tip; the
    /// Emberwarden 'S' then shoots the dummy 'c' — initiative M 20, T 15, S 10, c 1.
    /// </summary>
    private static (TestBattle Battle, CommandResult Shot) EmberwardenShootsBesideTwoCasters(params int[] rolls)
    {
        var battle = StartedWith(["M....TS...c"], new FixedDiceRoller([20, 15, 10, 1, .. rolls]), AskEveryReaction,
            ('M', TestContent.Kineticist(TestContent.AccelerateShot, TestContent.ThermalTip), P),
            ('T', TestContent.Thermalist(TestContent.ThermalTip), P),
            ('S', TestContent.Emberwarden, P),
            ('c', TestContent.Dummy(hp: 30), E));
        battle.Move('M', new GridPos(4, 0));
        battle.EndTurn('M');
        battle.EndTurn('T');
        return (battle, battle.Use('S', TestContent.RecurveBow.Abilities[0], 'c'));
    }

    private const string Accelerate = "accelerate_shot";
    private const string Heat = "thermal_tip";

    private static PendingReaction Offer(ReactionGroup group, char reactor, string ability) =>
        group.Offers.Single(o => o.Reactor == Id(reactor) && o.Ability.Value == ability);

    [Fact]
    public void AShot_OffersEveryReactionOfTheShootersSide_AsOneGroup()
    {
        var (battle, shot) = EmberwardenShootsBesideTwoCasters();

        var group = battle.Engine.PendingReactions;
        Assert.NotNull(group);
        Assert.True(group.OneEachAbility);
        Assert.Equal([Id('M'), Id('T')], group.Reactors);
        Assert.Equal(3, group.Offers.Count); // M: Accelerate Shot, Thermal Tip; T: Thermal Tip
        Assert.Equal(group.Offers[0], shot.Pending);
        Assert.Empty(shot.Events.OfType<DiceRolled>());
    }

    [Fact]
    public void TakingDifferentReactions_FromTwoReactors_AppliesBoth()
    {
        var (battle, _) = EmberwardenShootsBesideTwoCasters(7, 3, 2); // 7 + 4 + 2 = 13 vs 12; recurve bow 3, Accelerate 2
        var group = battle.Engine.PendingReactions!;

        var result = battle.Engine.Execute(ReactCommand.Choose(
            Id('M'), [Offer(group, 'M', Accelerate), Offer(group, 'T', Heat)]));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Null(result.Pending);
        Assert.Equal([Id('M'), Id('T')], result.Events.OfType<ReactionUsed>().Select(u => u.Reactor));
        Assert.True(result.Events.OfType<AttackRolled>().Single().Hit);
        Assert.False(battle.UnitOf('M').HasReaction);
        Assert.False(battle.UnitOf('T').HasReaction);
    }

    [Fact]
    public void AChoice_TakingASpellTwice_OrTwoForOneReactor_IsRejected()
    {
        var (battle, _) = EmberwardenShootsBesideTwoCasters();
        var group = battle.Engine.PendingReactions!;

        var twice = battle.Engine.Validate(ReactCommand.Choose(
            Id('M'), [Offer(group, 'M', Heat), Offer(group, 'T', Heat)]));
        var both = battle.Engine.Validate(ReactCommand.Choose(
            Id('M'), [Offer(group, 'M', Accelerate), Offer(group, 'M', Heat)]));

        Assert.Equal(ValidationReason.InvalidReactionChoice, twice.Reason);
        Assert.Equal(ValidationReason.InvalidReactionChoice, both.Reason);
    }

    [Fact]
    public void TakingNothing_DeclinesTheWholeGroup_AndKeepsEveryReaction()
    {
        var (battle, _) = EmberwardenShootsBesideTwoCasters(7, 3);

        var result = battle.Engine.Execute(ReactCommand.Choose(Id('T'), []));

        Assert.True(result.IsAccepted);
        Assert.Empty(result.Events.OfType<ReactionUsed>());
        Assert.True(battle.UnitOf('M').HasReaction);
        Assert.True(battle.UnitOf('T').HasReaction);
    }

    [Fact]
    public void LeavingTwoReachesAtOnce_AsksBothReactorsTogether_AndBothMayStrike()
    {
        // initiative g 20, A 10, B 5; both strikes: d20 15, d6 1
        var battle = StartedWith(["A...", "g...", "B..."], new FixedDiceRoller(20, 10, 5, 15, 1, 15, 1),
            AskEveryReaction,
            ('g', TestContent.Dummy(hp: 30), E), ('A', TestContent.Dummy(), P), ('B', TestContent.Dummy(), P));

        var walk = battle.Move('g', new GridPos(3, 1));
        var group = battle.Engine.PendingReactions;

        Assert.NotNull(group);
        Assert.False(group.OneEachAbility);
        Assert.Equal([Id('A'), Id('B')], group.Reactors);
        var rest = battle.Engine.Execute(ReactCommand.Choose(Id('A'), group.Offers));
        Assert.True(rest.IsAccepted, rest.Reason.ToString());
        Assert.Equal([Id('A'), Id('B')], rest.Events.OfType<OpportunityAttackMade>().Select(o => o.Attacker));
        Assert.Equal(new GridPos(3, 1), battle.UnitOf('g').Position);
        Assert.Single(walk.Events.OfType<UnitMoved>());
    }
}
