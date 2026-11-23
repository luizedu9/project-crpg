using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Bonus actions and reactions / opportunity attacks (spec §3.9, §3.12).</summary>
public sealed class ActionEconomyTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    /// <summary>Ranged only: never makes opportunity attacks itself.</summary>
    private static readonly UnitDefinition Walker = TestContent.Dummy(abilities: TestContent.Bow);

    private static readonly UnitDefinition Guard = TestContent.Dummy(abilities: TestContent.Strike);

    /// <summary>
    /// <c>c</c> guards (0,0); <c>A</c> stands next to it at (0,1) and acts first. Walking to (3,1) leaves the guard's
    /// reach when stepping from (1,1) to (2,1).
    /// </summary>
    private static TestBattle WalkerBesideGuard(UnitDefinition? guard = null, int walkerHp = 10, params int[] rolls) =>
        Started(["c...", "A..."], new FixedDiceRoller([20, 1, .. rolls]),
            ('A', Walker with { MaxHp = walkerHp }, P), ('c', guard ?? Guard, E));

    private static IEnumerable<Type> Shape(IEnumerable<IBattleEvent> events) =>
        events.Where(e => e is not ResourceChanged and not DiceRolled).Select(e => e.GetType());

    // ---- Bonus action

    [Fact]
    public void EveryTurn_StartsWithOneBonusAction()
    {
        var battle = WalkerBesideGuard();

        Assert.Equal(1, battle.UnitOf('A').Resources.BonusActions);
        battle.EndTurn('A');
        Assert.Equal(1, battle.UnitOf('c').Resources.BonusActions);
    }

    [Fact]
    public void AConsumableCostingTheBonusAction_LeavesTheAction_AndASecondIsRejected()
    {
        var potion = new ConsumableDefinition("potion", "Potion", [new HealEffect(DiceExpression.Parse("1d4"))])
        {
            Cost = new ItemUseCost(BonusActions: 1),
        };
        var hurt = Walker with { Items = [new ItemStack(potion, 2)] };
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 4, 2), ('A', hurt, P), ('c', Guard, E));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(1, 0));
        battle.Use('c', TestContent.Strike, 'A'); // 15 hits, 4 + 2 = 6 damage
        battle.EndTurn('c');

        Assert.True(battle.Engine.Execute(new UseItemCommand(Id('A'), "potion")).IsAccepted);

        Assert.Equal(new TurnResources(6, 1, 0, 0), battle.UnitOf('A').Resources);
        Assert.Equal(
            ValidationReason.NoBonusActionLeft,
            battle.Engine.Execute(new UseItemCommand(Id('A'), "potion")).Reason);
    }

    [Fact]
    public void ABonusActionAbility_SpendsTheBonusAction_NotTheAction()
    {
        var quick = TestContent.Strike with { Id = new AbilityId("quick"), Cost = AbilityCost.BonusAction };
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 1, 1),
            ('A', TestContent.Dummy(abilities: [quick, TestContent.Strike]), P), ('c', TestContent.Dummy(hp: 30), E));

        Assert.True(battle.Use('A', quick, 'c').IsAccepted);

        Assert.Equal(new TurnResources(6, 1, 0, 0), battle.UnitOf('A').Resources);
        Assert.Equal(ValidationReason.NoBonusActionLeft, battle.Use('A', quick, 'c').Reason);
        Assert.True(battle.Use('A', TestContent.Strike, 'c').IsAccepted);
    }

    // ---- Opportunity attacks

    [Fact]
    public void LeavingMeleeReach_ProvokesAnOpportunityAttack_ThenTheWalkGoesOn()
    {
        var battle = WalkerBesideGuard(rolls: [15, 4]); // hit, 4 + 2 = 6 damage

        var events = battle.Move('A', new GridPos(3, 1)).Events;

        Assert.Equal(
            new[]
            {
                typeof(UnitMoved), typeof(OpportunityAttackMade), typeof(AbilityUsed), typeof(AttackRolled),
                typeof(DamageDealt), typeof(UnitMoved),
            },
            Shape(events));
        var moves = events.OfType<UnitMoved>().ToList();
        Assert.Equal(new[] { new GridPos(0, 1), new GridPos(1, 1) }, moves[0].Path);
        Assert.Equal(new[] { new GridPos(1, 1), new GridPos(2, 1), new GridPos(3, 1) }, moves[1].Path);
        Assert.Equal(new[] { 1, 2 }, moves.Select(m => m.CostSpent));
        Assert.Equal(new OpportunityAttackMade(Id('c'), Id('A'), TestContent.Strike.Id), events.OfType<OpportunityAttackMade>().Single());
        Assert.Equal(new AbilityUsed(Id('c'), TestContent.Strike.Id, new GridPos(1, 1), "strike"), events.OfType<AbilityUsed>().Single());
        Assert.Equal(new GridPos(3, 1), battle.UnitOf('A').Position);
        Assert.Equal(6 - 3, battle.UnitOf('A').Resources.MovePoints);
        Assert.Equal(4, battle.UnitOf('A').Hp);
        Assert.False(battle.UnitOf('c').HasReaction);
    }

    [Fact]
    public void MovingInsideTheReach_DoesNotProvoke()
    {
        var battle = WalkerBesideGuard();

        var events = battle.Move('A', new GridPos(1, 1)).Events;

        Assert.Empty(events.OfType<OpportunityAttackMade>());
        Assert.True(battle.UnitOf('c').HasReaction);
    }

    [Fact]
    public void TheReaction_IsSpentOncePerRound_AndRefreshesAtTheReactorsOwnTurn()
    {
        var battle = WalkerBesideGuard(rolls: [1, 1]); // both opportunity attacks miss
        battle.Move('A', new GridPos(3, 1));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(2, 0)); // next to A again
        battle.EndTurn('c');

        Assert.True(battle.UnitOf('c').HasReaction);
        var events = battle.Move('A', new GridPos(0, 1)).Events;

        Assert.Single(events.OfType<OpportunityAttackMade>());
        Assert.False(battle.UnitOf('c').HasReaction);
    }

    [Fact]
    public void ASpentReaction_LetsTheUnitLeaveFreely()
    {
        var battle = Started(["cB..", "A..."], new FixedDiceRoller(20, 10, 1, 1),
            ('A', Walker, P), ('B', Walker, P), ('c', Guard, E));
        battle.Move('A', new GridPos(3, 1)); // provokes; the miss spends c's reaction
        battle.EndTurn('A');

        var events = battle.Move('B', new GridPos(3, 0)).Events;

        Assert.Empty(events.OfType<OpportunityAttackMade>());
    }

    [Fact]
    public void RangedOnlyUnits_AndAllies_DoNotReact()
    {
        var archer = Started(["c...", "A..."], new FixedDiceRoller(20, 1), ('A', Walker, P), ('c', Walker, E));
        var ally = Started(["c...", "A...", "..e."], new FixedDiceRoller(20, 1, 1),
            ('A', Walker, P), ('c', Guard, P), ('e', Walker, E));

        Assert.Empty(archer.Move('A', new GridPos(3, 1)).Events.OfType<OpportunityAttackMade>());
        Assert.Empty(ally.Move('A', new GridPos(3, 1)).Events.OfType<OpportunityAttackMade>());
    }

    [Fact]
    public void AnUnarmedUnitWithoutInnateAttacks_DoesNotReact_ButOneHoldingAMeleeWeaponDoes()
    {
        var unarmed = TestContent.Armed();
        var armed = TestContent.Armed(weapons: TestContent.Scimitar);

        Assert.Empty(WalkerBesideGuard(unarmed).Move('A', new GridPos(3, 1)).Events.OfType<OpportunityAttackMade>());
        Assert.Single(WalkerBesideGuard(armed, rolls: [1]).Move('A', new GridPos(3, 1)).Events.OfType<OpportunityAttackMade>());
    }

    [Fact]
    public void DefeatedByAnOpportunityAttack_TheMoveStops_AndTheTurnEnds()
    {
        var battle = Started(["c...", "A...", "...B"], new FixedDiceRoller(20, 10, 1, 15, 4),
            ('A', Walker with { MaxHp = 5 }, P), ('B', Walker, P), ('c', Guard, E));

        var events = battle.Move('A', new GridPos(3, 1)).Events;

        Assert.Equal(
            new[]
            {
                typeof(UnitMoved), typeof(OpportunityAttackMade), typeof(AbilityUsed), typeof(AttackRolled),
                typeof(DamageDealt), typeof(UnitDefeated), typeof(TurnEnded), typeof(TurnStarted),
            },
            Shape(events));
        Assert.Equal(new GridPos(1, 1), battle.UnitOf('A').Position);
        Assert.Equal(Id('B'), battle.State.ActiveUnit);
    }

    [Fact]
    public void PreviewMove_ListsTheOpportunityAttacksOfThePath()
    {
        var battle = WalkerBesideGuard();

        Assert.Equal(
            new[] { new OpportunityThreat(Id('c'), TestContent.Strike.Id, new GridPos(1, 1), 1) },
            battle.Engine.PreviewMove(Id('A'), new GridPos(3, 1)));
        Assert.Empty(battle.Engine.PreviewMove(Id('A'), new GridPos(1, 1)));
        Assert.Empty(battle.Engine.PreviewMove(Id('A'), new GridPos(0, 0))); // occupied: unreachable
    }
}
