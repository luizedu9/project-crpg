using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Reactions offered at one moment are asked together: one per reactor, each spell once (Rulebook §6.1).</summary>
public sealed class ReactionGroupTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    /// <summary>A lab Deflect (Rulebook §10) for 1 mana: +8 Defense against a projectile on you or an adjacent ally.</summary>
    private static readonly AbilityDefinition LabWard = TestContent.Spell(
        "lab_ward", SpellSchool.Electric, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1",
        new ManaCost(1), new DeflectEffect(8)) with { Cost = AbilityCost.Reaction };

    /// <summary>A second lab Deflect, +10 Defense, so two different wards can be offered.</summary>
    private static readonly AbilityDefinition GreatWard = LabWard with
    {
        Id = new AbilityId("great_ward"),
        Spell = LabWard.Spell! with { Effects = [new DeflectEffect(10)] },
    };

    /// <summary>
    /// The enemy Emberwarden 'S' shoots the dummy 'c' standing between 'M' (the lab ward and the great ward) and 'T' (the
    /// great ward), both beside it — initiative S 20, M 15, T 10, c 1; the shot rolls 15 (+4 = 19 vs 12: a Hit), then 3.
    /// </summary>
    private static (TestBattle Battle, CommandResult Shot) EmberwardenShootsBesideTwoCasters()
    {
        var battle = StartedWith(["McT..S"], new FixedDiceRoller([20, 15, 10, 1, 15, 3]), AskEveryReaction,
            ('S', TestContent.Emberwarden, E),
            ('M', TestContent.Electrician(LabWard, GreatWard), P),
            ('T', TestContent.Electrician(GreatWard), P),
            ('c', TestContent.Dummy(hp: 30), P));
        return (battle, battle.Use('S', TestContent.RecurveBow.Abilities[0], 'c'));
    }

    private const string Ward = "lab_ward";
    private const string Great = "great_ward";

    private static PendingReaction Offer(ReactionGroup group, char reactor, string ability) =>
        group.Offers.Single(o => o.Reactor == Id(reactor) && o.Ability.Value == ability);

    [Fact]
    public void AShot_OffersEveryWardOfTheTargetsSide_AsOneGroup()
    {
        var (battle, shot) = EmberwardenShootsBesideTwoCasters();

        var group = battle.Engine.PendingReactions;
        Assert.NotNull(group);
        Assert.True(group.OneEachAbility);
        Assert.Equal([Id('M'), Id('T')], group.Reactors);
        Assert.Equal(3, group.Offers.Count); // M: lab ward, great ward; T: great ward
        Assert.Equal(group.Offers[0], shot.Pending);
        Assert.Empty(shot.Events.OfType<AttackRolled>()); // the outcome waits for the reactions
    }

    [Fact]
    public void TakingTwoReactions_FromTwoReactors_AppliesThemInOrder()
    {
        var (battle, _) = EmberwardenShootsBesideTwoCasters();
        var group = battle.Engine.PendingReactions!;

        var result = battle.Engine.Execute(ReactCommand.Choose(
            Id('M'), [Offer(group, 'M', Ward), Offer(group, 'T', Great)]));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Null(result.Pending);
        // M's Deflect turns the hit aside first; T's then has nothing to do, so T keeps its reaction
        Assert.Equal([Id('M')], result.Events.OfType<ReactionUsed>().Select(u => u.Reactor));
        Assert.Equal([8], result.Events.OfType<AttackDeflected>().Select(d => d.DefenseBonus));
        Assert.False(battle.UnitOf('M').HasReaction);
        Assert.True(battle.UnitOf('T').HasReaction);
    }

    [Fact]
    public void AChoice_TakingASpellTwice_OrTwoForOneReactor_IsRejected()
    {
        var (battle, _) = EmberwardenShootsBesideTwoCasters();
        var group = battle.Engine.PendingReactions!;

        var twice = battle.Engine.Validate(ReactCommand.Choose(
            Id('M'), [Offer(group, 'M', Great), Offer(group, 'T', Great)]));
        var both = battle.Engine.Validate(ReactCommand.Choose(
            Id('M'), [Offer(group, 'M', Ward), Offer(group, 'M', Great)]));

        Assert.Equal(ValidationReason.InvalidReactionChoice, twice.Reason);
        Assert.Equal(ValidationReason.InvalidReactionChoice, both.Reason);
    }

    [Fact]
    public void TakingNothing_DeclinesTheWholeGroup_AndKeepsEveryReaction()
    {
        var (battle, _) = EmberwardenShootsBesideTwoCasters();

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
