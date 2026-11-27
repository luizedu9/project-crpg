using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Reactions are a choice (Rulebook §6.1): a command stops with a pending reaction until its reactor answers. 'A' (a plain
/// dummy) walks away from the guard 'c' (a dummy whose Strike is 1d6+2), provoking an opportunity attack.
/// </summary>
public sealed class ReactionTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly GridPos Away = new(3, 1);

    private static TestBattle Asking(params int[] rolls) =>
        StartedWith(["c...", "A..."], new FixedDiceRoller([20, 1, .. rolls]), AskEveryReaction,
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

    [Fact]
    public void AProvokingMove_StopsWithThePendingOpportunityAttack_AfterTheWalkSoFar()
    {
        var battle = Asking();

        var result = battle.Move('A', Away);

        Assert.True(result.IsAccepted);
        Assert.Equal(
            new PendingReaction(Id('c'), TestContent.Strike.Id, ReactionTrigger.OpportunityAttack, Id('A'), Id('A')),
            result.Pending);
        Assert.Equal(result.Pending, battle.Engine.PendingReaction);
        Assert.Equal(new[] { new GridPos(0, 1), new GridPos(1, 1) }, result.Events.OfType<UnitMoved>().Single().Path);
        Assert.Equal(new GridPos(1, 1), battle.UnitOf('A').Position);
        Assert.Empty(result.Events.OfType<OpportunityAttackMade>());
    }

    [Fact]
    public void TakingTheReaction_Strikes_ThenTheWalkGoesOn()
    {
        var battle = Asking(15, 4); // hit, 4 + 2 = 6
        battle.Move('A', Away);

        var result = battle.React(true);

        Assert.True(result.IsAccepted);
        Assert.Null(result.Pending);
        Assert.Null(battle.Engine.PendingReaction);
        Assert.Single(result.Events.OfType<OpportunityAttackMade>());
        Assert.Equal(6, result.Events.OfType<DamageDealt>().Single().Amount);
        Assert.Equal(Away, result.Events.OfType<UnitMoved>().Single().Path[^1]);
        Assert.Equal(Away, battle.UnitOf('A').Position);
        Assert.False(battle.UnitOf('c').HasReaction);
    }

    [Fact]
    public void DecliningTheReaction_KeepsIt_AndTheWalkGoesOn()
    {
        var battle = Asking();
        battle.Move('A', Away);

        var result = battle.React(false);

        Assert.Empty(result.Events.OfType<OpportunityAttackMade>());
        Assert.Empty(result.Events.OfType<AttackRolled>());
        Assert.Equal(Away, battle.UnitOf('A').Position);
        Assert.Equal(6 - 3, battle.UnitOf('A').Resources.MovePoints);
        Assert.True(battle.UnitOf('c').HasReaction);
    }

    [Fact]
    public void WhileAReactionIsPending_OnlyItsReactorsAnswerIsAccepted()
    {
        var battle = Asking();
        battle.Move('A', Away);

        Assert.Equal(ValidationReason.ReactionPending, battle.EndTurn('A').Reason);
        Assert.Equal(ValidationReason.ReactionPending, battle.Move('A', new GridPos(0, 1)).Reason);
        Assert.Equal(
            ValidationReason.NotYourReaction, battle.Engine.Execute(new ReactCommand(Id('A'), true)).Reason);
        Assert.True(battle.Engine.Execute(new ReactCommand(Id('c'), false)).IsAccepted);
    }

    [Fact]
    public void AnAnswer_WithNothingPending_IsRejected()
    {
        var battle = Asking();

        Assert.Equal(ValidationReason.NoReactionPending, battle.Engine.Execute(new ReactCommand(Id('c'), true)).Reason);
    }

    [Fact]
    public void APolicy_AnswersWithoutStopping()
    {
        var battle = StartedWith(["c...", "A..."], new FixedDiceRoller(20, 1), _ => false,
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        var result = battle.Move('A', Away);

        Assert.Null(result.Pending);
        Assert.Empty(result.Events.OfType<OpportunityAttackMade>());
        Assert.Equal(Away, battle.UnitOf('A').Position);
    }

    [Fact]
    public void GetOpportunityAttack_IsTheFirstMeleeAttack_ElseTheUnarmedStrike()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Kineticist(), P), ('c', TestContent.Arcwright(), E));

        Assert.Equal(TestContent.Longsword.Abilities[0], battle.Engine.GetOpportunityAttack(Id('A')));
        Assert.Equal(battle.State.Rules.UnarmedStrike, battle.Engine.GetOpportunityAttack(Id('c'))); // Rulebook §6.2, §8.1
    }

    [Fact]
    public void AReactionSpell_CannotBeCastWithACommand()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Kineticist(TestContent.Deflect), P), ('c', TestContent.Dummy(), E));

        Assert.Equal(ValidationReason.ReactionOnly, battle.Use('A', TestContent.Deflect, 'A').Reason);
    }
}
