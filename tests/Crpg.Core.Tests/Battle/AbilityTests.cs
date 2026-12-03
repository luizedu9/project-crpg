using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>The UseAbility command: validation, attack events, defeat and victory (PROJECT_SPEC §4.2, Rulebook §5).</summary>
public sealed class AbilityTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static TestBattle Duel(string[] rows, params int[] rollsAfterInitiative) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rollsAfterInitiative]),
            ('A', TestContent.Dummy(finesse: 4), P), ('c', TestContent.Dummy(hp: 10, defense: 12), E));

    [Fact]
    public void Attack_Hit_EmitsUsedRolledDamage_AndSpendsAction()
    {
        var battle = Duel(["Ac"], 10, 4);

        var result = battle.Use('A', TestContent.Strike, 'c');

        Assert.True(result.IsAccepted);
        Assert.Equal(
            new IBattleEvent[]
            {
                new AbilityUsed(Id('A'), TestContent.Strike.Id, new GridPos(1, 0), "strike", Crpg.Core.Abilities.AbilitySource.Innate),
                new AttackRolled(Id('A'), Id('c'), 10, 14, 12, Crpg.Core.Abilities.RollOutcome.Hit, Crpg.Core.Abilities.Delivery.Melee),
                new ResourceChanged(Id('A'), Crpg.Core.Magic.PoolKind.Kinetic, 0, 4, Crpg.Core.Magic.ResourceChangeCause.Gain),
                new DamageDealt(Id('c'), 6, Crpg.Core.Abilities.DamageType.Physical, 4),
            },
            result.Events.Where(e => e is not DiceRolled));
        Assert.Equal(
            [
                "AbilityUsed { User = A, Ability = strike, Target = (1, 0), VisualId = strike, Source = Innate }",
                "DiceRolled A → c Attack [d20 10] +4 = 14 vs 12 hit",
                "AttackRolled { Attacker = A, Target = c, NaturalRoll = 10, Total = 14, TargetDefense = 12, Outcome = Hit, Delivery = Melee, Hit = True, Critical = False, Graze = False }",
                "ResourceChanged { Unit = A, Pool = Kinetic, Before = 0, After = 4, Cause = Gain, Delta = 4 }",
                "DiceRolled A → c Damage [d6 4] +2 = 6 Physical",
                "DamageDealt { Target = c, Amount = 6, Type = Physical, HpAfter = 4, Adjusted = 0 }",
            ],
            result.Events.Select(EventText.Describe));
        Assert.Equal(4, battle.UnitOf('c').Hp);
        Assert.Equal(2, battle.UnitOf('A').Resources.Tokens);
    }

    [Fact]
    public void Attack_Miss_IsARealEvent_AndSpendsItsToken()
    {
        var battle = Duel(["Ac"], 2);

        var result = battle.Use('A', TestContent.Strike, 'c');

        var rolled = Assert.IsType<AttackRolled>(result.Events[2]);
        Assert.False(rolled.Hit);
        Assert.Equal(3, result.Events.Count); // AbilityUsed, DiceRolled, AttackRolled
        Assert.Equal(10, battle.UnitOf('c').Hp);
        Assert.Equal(2, battle.UnitOf('A').Resources.Tokens);
    }

    [Fact]
    public void RejectedAttack_SpendsNoToken()
    {
        var dice = new FixedDiceRoller(20, 1);
        var battle = Started(["A..c"], dice, ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        var result = battle.Use('A', TestContent.Strike, 'c');

        Assert.Equal(ValidationReason.OutOfRange, result.Reason);
        Assert.Empty(result.Events);
        Assert.Equal(3, battle.UnitOf('A').Resources.Tokens);
        Assert.Equal(0, dice.Remaining);
    }

    [Fact]
    public void Attack_TheFirstCostsOneToken_TheSecondTwo_AThirdIsRejected()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 1, 1), // two natural 1s: misses
            ('A', TestContent.Dummy(abilities: TestContent.Strike), P), ('c', TestContent.Dummy(), E));

        Assert.True(battle.Use('A', TestContent.Strike, 'c').IsAccepted);
        Assert.Equal(new TurnResources(0, 2, 0) { WeaponAttacks = 1 }, battle.UnitOf('A').Resources);
        Assert.True(battle.Use('A', TestContent.Strike, 'c').IsAccepted);
        Assert.Equal(0, battle.UnitOf('A').Resources.Tokens);
        Assert.Equal(ValidationReason.NoTokensLeft, battle.Use('A', TestContent.Strike, 'c').Reason);
    }

    [Fact]
    public void Attack_MeleeRange1_IncludesDiagonals()
    {
        var battle = Duel(["A.", ".c"], 2);

        Assert.True(battle.Use('A', TestContent.Strike, 'c').IsAccepted);
    }

    [Fact]
    public void Attack_Ranged_CannotTargetAnAdjacentEnemy()
    {
        var dice = new FixedDiceRoller(20, 1, 15);
        var battle = Started(["Ac"], dice,
            ('A', TestContent.Dummy(abilities: TestContent.Spear), P), ('c', TestContent.Dummy(), E));

        Assert.Equal(ValidationReason.OutOfRange, battle.Use('A', TestContent.Spear, 'c').Reason);
        Assert.Equal(1, dice.Remaining);
    }

    [Fact]
    public void Setup_RejectsARangedAbilityThatReachesAdjacentCells()
    {
        var pointBlank = TestContent.Spear with { MinRange = 1 };

        Assert.Throws<ArgumentException>(() => Create(["Ac"], new FixedDiceRoller(),
            ('A', TestContent.Dummy(abilities: pointBlank), P), ('c', TestContent.Dummy(), E)));
    }

    [Fact]
    public void Attack_RangedBelowMinRange_OutOfRange()
    {
        Assert.Equal(ValidationReason.OutOfRange, Duel(["Ac"]).Use('A', TestContent.Bow, 'c').Reason);
    }

    [Fact]
    public void Attack_ThroughWall_NoLineOfSight()
    {
        Assert.Equal(ValidationReason.NoLineOfSight, Duel(["A.#.c"]).Use('A', TestContent.Bow, 'c').Reason);
    }

    [Fact]
    public void Attack_UnitsDoNotBlockLineOfSight()
    {
        var battle = Started(["A.B.c"], new FixedDiceRoller(20, 1, 1, 2),
            ('A', TestContent.Dummy(), P), ('B', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        Assert.True(battle.Use('A', TestContent.Bow, 'c').IsAccepted);
    }

    [Fact]
    public void Attack_AllyOrEmptyCell_InvalidTarget()
    {
        var battle = Started(["AB.c"], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Dummy(), P), ('B', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        Assert.Equal(ValidationReason.InvalidTarget, battle.Use('A', TestContent.Strike, 'B').Reason);
        Assert.Equal(ValidationReason.InvalidTarget, battle.Use('A', TestContent.Bow, new GridPos(2, 0)).Reason);
    }

    [Fact]
    public void Attack_UnknownAbility_IsRejected()
    {
        var battle = Duel(["Ac"]);

        Assert.Equal(ValidationReason.UnknownAbility, battle.Use('A', TestContent.Spear, 'c').Reason);
    }

    [Fact]
    public void Attack_Natural20_IsCritical_AndDoublesDice()
    {
        var battle = Duel(["Ac"], 20, 3, 4);

        var events = battle.Use('A', TestContent.Strike, 'c').Events;
        var rolled = Assert.Single(events.OfType<AttackRolled>());

        Assert.True(rolled.Critical);
        Assert.Equal(
            "DiceRolled A → c Damage [d6 3, d6 4] +2 = 9 Physical",
            EventText.Describe(events.OfType<DiceRolled>().Last()));
        Assert.Equal(1, battle.UnitOf('c').Hp); // 10 − (3 + 4 + 2): 2d6+2
    }

    [Fact]
    public void Defeat_RemovesFromTurnOrder_FreesCell_AndIsSkipped()
    {
        var battle = Started(["Ac.d"], new FixedDiceRoller(20, 5, 1, 15, 6),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(hp: 3), E), ('d', TestContent.Dummy(), E));

        var result = battle.Use('A', TestContent.Strike, 'c');

        Assert.Equal(new UnitDefeated(Id('c')), result.Events[^1]);
        Assert.False(battle.UnitOf('c').IsAlive);
        Assert.Equal(0, battle.UnitOf('c').Hp);
        Assert.Equal(new[] { Id('A'), Id('d') }, battle.State.TurnOrder);
        Assert.Null(battle.State.UnitAt(new GridPos(1, 0)));
        Assert.True(battle.Move('A', new GridPos(1, 0)).IsAccepted);
        Assert.Equal(Id('d'), Assert.IsType<TurnStarted>(battle.EndTurn('A').Events[^1]).Unit);
    }

    [Fact]
    public void Victory_WhenLastEnemyIsDefeated_EndsBattle()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 15, 6),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(hp: 3), E));

        var result = battle.Use('A', TestContent.Strike, 'c');

        Assert.Equal(new BattleEnded(Faction.Player), result.Events[^1]);
        Assert.Equal(BattlePhase.Ended, battle.State.Phase);
        Assert.Equal(Faction.Player, battle.State.Winner);
        Assert.Null(battle.State.ActiveUnit);
        Assert.Equal(ValidationReason.BattleOver, battle.EndTurn('A').Reason);
    }
}
