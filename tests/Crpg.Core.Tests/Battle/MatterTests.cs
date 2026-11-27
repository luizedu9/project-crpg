using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// The Matter school (Rulebook §16): stone from plain ground within 1, rubble, and its ten spells. 'A' is the test mage
/// (Might 2, Finesse 0, Intellect 0, 10 mana, Defense 12); other letters are 30 HP dummies (Defense 12). In maps
/// <c>%</c> is rubble, <c>,</c> water. Initiative rolls come first, one per unit in argument order (A rolls 20).
/// </summary>
public sealed class MatterTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static (char, UnitDefinition, Faction) Caster(params AbilityDefinition[] spells) =>
        ('A', TestContent.Arcwright() with { Spells = spells }, P);

    private static (char, UnitDefinition, Faction) Foe(char marker) => (marker, TestContent.Dummy(hp: 30), E);

    private static (char, UnitDefinition, Faction) Friend(char marker) => (marker, TestContent.Dummy(hp: 30), P);

    private static bool IsRubble(TestBattle battle, int x, int y) =>
        battle.State.Ground.Has(new GridPos(x, y), GroundState.Rubble);

    private static CommandResult Cast(
        TestBattle battle, AbilityDefinition spell, GridPos target, GridPos? second = null,
        IReadOnlyList<GridPos>? chosen = null) =>
        battle.Engine.Execute(new UseAbilityCommand(Id('A'), spell.Id, target, second, chosen));

    // ---- Stone (Rulebook §16)

    [Fact]
    public void Stone_TakesTheCastersCellFirst_ThenRowOrder_AndLeavesRubble()
    {
        var battle = Started([".....", ".A...", ".....", "....c"], new FixedDiceRoller(20, 1),
            Caster(TestContent.Stoneskin), Foe('c'));

        var result = battle.Use('A', TestContent.Stoneskin, 'A');

        Assert.True(result.IsAccepted);
        Assert.True(IsRubble(battle, 1, 1));
        Assert.True(IsRubble(battle, 0, 0));
        Assert.Equal(2, battle.State.Ground.CellsWith(GroundState.Rubble).Count);
        Assert.Contains(result.Events, e => e is GroundChanged { State: GroundState.Rubble, Cause: GroundChangeCause.Stone });
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Stone_OnlyFromPlainGround_AndACellUnderAUnitCounts()
    {
        // A's neighbours: rubble, water and a wall don't count; the ally's cell does
        var battle = Started(["%,b", "#A.", "..c"], new FixedDiceRoller(20, 1, 1),
            Caster(TestContent.Stoneskin), Friend('b'), Foe('c'));

        battle.Use('A', TestContent.Stoneskin, 'A');

        Assert.True(IsRubble(battle, 1, 1));
        Assert.True(IsRubble(battle, 2, 0)); // under the ally
        Assert.True(battle.State.IsWet(new GridPos(1, 0)));
    }

    [Fact]
    public void Stone_TooFewPlainCells_IsRefused_AndNothingIsPaid()
    {
        var battle = Started(["###.", "#A#.", "###c"], new FixedDiceRoller(20, 1), Caster(TestContent.Stoneskin), Foe('c'));

        var result = battle.Use('A', TestContent.Stoneskin, 'A');

        Assert.Equal(ValidationReason.NotEnoughStone, result.Reason);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
        Assert.Empty(battle.State.Ground.CellsWith(GroundState.Rubble));
    }

    [Fact]
    public void Stone_PickedCellsAreTakenFirst_TheRestInTheSuggestedOrder()
    {
        var battle = Started([".....", ".A...", ".....", "....c"], new FixedDiceRoller(20, 1),
            Caster(TestContent.StoneShard), Foe('c'));

        var self = battle.UnitOf('A').Position;
        Assert.Equal(
            [new GridPos(1, 1), new GridPos(0, 0), new GridPos(1, 0), new GridPos(2, 0), new GridPos(0, 1),
             new GridPos(2, 1), new GridPos(0, 2), new GridPos(1, 2), new GridPos(2, 2)],
            battle.Engine.GetChoosableCells(Id('A'), TestContent.StoneShard.Id, new GridPos(4, 3)));
        Assert.Equal(2, battle.Engine.GetMaxChosenCells(Id('A'), TestContent.StoneShard.Id));
        Assert.Equal([new GridPos(2, 2), self],
            battle.Engine.PreviewCost(Id('A'), TestContent.StoneShard.Id, [new GridPos(2, 2)])!.StoneCells);

        var dice = new FixedDiceRoller(20, 1, 1); // the shot misses: the stone is spent anyway (Rulebook §2.5)
        battle = Started([".....", ".A...", ".....", "....c"], dice, Caster(TestContent.StoneShard), Foe('c'));
        Assert.True(Cast(battle, TestContent.StoneShard, new GridPos(4, 3), chosen: [new GridPos(2, 2), new GridPos(0, 2)])
            .IsAccepted);

        Assert.True(IsRubble(battle, 2, 2));
        Assert.True(IsRubble(battle, 0, 2));
        Assert.False(IsRubble(battle, 1, 1));
    }

    [Fact]
    public void Stone_PickingACellThatIsntPlainGround_IsRefused()
    {
        var battle = Started([",....", ".A...", ".....", "....c"], new FixedDiceRoller(20, 1),
            Caster(TestContent.StoneShard), Foe('c'));

        var result = Cast(battle, TestContent.StoneShard, new GridPos(4, 3), chosen: [new GridPos(0, 0)]);

        Assert.Equal(ValidationReason.InvalidChosenCell, result.Reason);
    }

    [Fact]
    public void RubbleImmunity_RemovesTheRubbleCost()
    {
        var plain = Started(["A%%%.c"], new FixedDiceRoller(20, 1), Caster(), Foe('c'));
        var immune = Started(["A%%%.c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Arcwright() with { RubbleImmunity = true }, P), Foe('c'));

        Assert.True(plain.Move('A', new GridPos(4, 0)).IsAccepted);
        Assert.True(immune.Move('A', new GridPos(4, 0)).IsAccepted);

        Assert.Equal(1, plain.UnitOf('A').Resources.Tokens); // 1 + 2 + 2 + 2: a second Stride action
        Assert.Equal(2, immune.UnitOf('A').Resources.Tokens); // 4 points: one Stride action
    }

    // ---- Spells

    [Fact]
    public void StoneShard_Hits_ForD8PlusMight()
    {
        var battle = Started(["A...c", "....."], new FixedDiceRoller(20, 1, 15, 5), Caster(TestContent.StoneShard), Foe('c'));

        Assert.True(battle.Use('A', TestContent.StoneShard, 'c').IsAccepted);

        Assert.Equal(23, battle.UnitOf('c').Hp);
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void PiezoSpike_Hit_DamagesAndCharges_AGraze_DoesntCharge()
    {
        var hit = Started(["Ac", ".."], new FixedDiceRoller(20, 1, 15, 3), Caster(TestContent.PiezoSpike), Foe('c'));
        var graze = Started(["Ac", ".."], new FixedDiceRoller(20, 1, 10, 3), Caster(TestContent.PiezoSpike), Foe('c'));

        hit.Use('A', TestContent.PiezoSpike, 'c');
        graze.Use('A', TestContent.PiezoSpike, 'c');

        Assert.Equal((25, true), (hit.UnitOf('c').Hp, hit.UnitOf('c').HasCondition("charged")));
        Assert.Equal((27, false), (graze.UnitOf('c').Hp, graze.UnitOf('c').HasCondition("charged")));
    }

    [Fact]
    public void Tremor_HitsEveryOtherUnitAround_AHitCostsTheReaction()
    {
        // b (ally, Hit: 2 + 2) then c (Graze: half of 3 + 2); the caster is spared, d is out of reach
        var battle = Started(["b...", ".Ac.", "...d"], new FixedDiceRoller(20, 1, 1, 1, 15, 2, 10, 3),
            Caster(TestContent.Tremor), Friend('b'), Foe('c'), Foe('d'));

        var result = battle.Use('A', TestContent.Tremor, 'A');

        Assert.True(result.IsAccepted);
        Assert.Equal((26, false), (battle.UnitOf('b').Hp, battle.UnitOf('b').HasReaction));
        Assert.Equal((27, true), (battle.UnitOf('c').Hp, battle.UnitOf('c').HasReaction));
        Assert.Equal(30, battle.UnitOf('d').Hp);
        Assert.Equal(20, battle.UnitOf('A').Hp);
        Assert.Single(result.Events.OfType<ReactionLost>(), e => e.Unit == Id('b'));
        Assert.Equal(4, battle.State.Ground.CellsWith(GroundState.Rubble).Count);
    }

    [Fact]
    public void Pin_RollsAgainstAnEnemy_AndAnAllyIsPinnedWithoutARoll()
    {
        var battle = Started(["A..c", "b..."], new FixedDiceRoller(20, 1, 1, 15), Caster(TestContent.Pin), Friend('b'), Foe('c'));

        battle.Use('A', TestContent.Pin, 'c');
        battle.Use('A', TestContent.Pin, 'b'); // no roll: the dice would run out

        Assert.True(battle.UnitOf('c').HasCondition("pinned"));
        Assert.True(battle.UnitOf('b').HasCondition("pinned"));
    }

    [Fact]
    public void Stoneskin_GivesTwoDefense()
    {
        var battle = Started(["A...", "...c"], new FixedDiceRoller(20, 1), Caster(TestContent.Stoneskin), Foe('c'));

        battle.Use('A', TestContent.Stoneskin, 'A');

        Assert.Equal(14, battle.UnitOf('A').DefenseAgainst(Delivery.Melee));
    }

    [Fact]
    public void GroundSlide_CarriesTheTarget_AndSmoothsTheRubbleItEnters()
    {
        var battle = Started(["....", "A%%.", "...c"], new FixedDiceRoller(20, 1), Caster(TestContent.GroundSlide), Foe('c'));

        var result = Cast(battle, TestContent.GroundSlide, new GridPos(0, 1), new GridPos(3, 1));

        Assert.True(result.IsAccepted);
        Assert.Equal(new GridPos(3, 1), battle.UnitOf('A').Position);
        Assert.True(IsRubble(battle, 0, 1)); // the stone it paid
        Assert.False(IsRubble(battle, 1, 1));
        Assert.False(IsRubble(battle, 2, 1));
        Assert.Equal(0, battle.UnitOf('A').Kinetic.Value);
        Assert.Contains(result.Events, e => e is UnitPushed { StoppedEarly: false, CellsMoved: 3 });
    }

    [Fact]
    public void GroundSlide_CarriesAPinnedAlly()
    {
        var battle = Started(["A.b...", "......", ".....c"], new FixedDiceRoller(20, 1, 1),
            Caster(TestContent.GroundSlide, TestContent.Pin), Friend('b'), Foe('c'));
        battle.Use('A', TestContent.Pin, 'b');

        Assert.True(Cast(battle, TestContent.GroundSlide, new GridPos(2, 0), new GridPos(5, 0)).IsAccepted);

        Assert.Equal(new GridPos(5, 0), battle.UnitOf('b').Position);
    }

    [Theory]
    [InlineData(4, 1)] // four cells
    [InlineData(2, 2)] // not a straight line
    [InlineData(3, 0)] // the ally's own cell: no cell moved
    public void GroundSlide_BadDestination_IsRefused(int x, int y)
    {
        var battle = Started(["..b..", "A....", "....c"], new FixedDiceRoller(20, 1, 1),
            Caster(TestContent.GroundSlide), Friend('b'), Foe('c'));

        var target = x == 3 ? new GridPos(2, 0) : new GridPos(0, 1);
        var to = x == 3 ? new GridPos(2, 0) : new GridPos(x, y); // b to its own cell: no cell moved
        Assert.Equal(ValidationReason.InvalidDestination, Cast(battle, TestContent.GroundSlide, target, to).Reason);
        Assert.Equal(ValidationReason.SecondTargetMissing, Cast(battle, TestContent.GroundSlide, target).Reason);
    }

    [Fact]
    public void GroundSlide_StopsBeforeAUnit()
    {
        var battle = Started(["Ab..", "...c"], new FixedDiceRoller(20, 1, 1), Caster(TestContent.GroundSlide), Friend('b'), Foe('c'));

        Assert.Equal(ValidationReason.InvalidDestination,
            Cast(battle, TestContent.GroundSlide, new GridPos(0, 0), new GridPos(2, 0)).Reason);
        Assert.Equal([new GridPos(0, 1), new GridPos(1, 1)],
            battle.Engine.GetSecondTargetingArea(Id('A'), TestContent.GroundSlide.Id, new GridPos(0, 0))
                .ValidTargets.Where(c => c.Y == 1 && c.X < 2));
    }

    [Fact]
    public void StonePillar_RaisesAPermanentTwelveHpObject_OnAnEmptyCell()
    {
        var battle = Started(["A...", "..c.", "...."], new FixedDiceRoller(20, 1), Caster(TestContent.StonePillar), Foe('c'));

        Assert.Equal(ValidationReason.InvalidTarget, battle.Use('A', TestContent.StonePillar, 'c').Reason);
        Assert.True(battle.Use('A', TestContent.StonePillar, new GridPos(2, 0)).IsAccepted);

        var pillar = battle.State.UnitAt(new GridPos(2, 0))!;
        Assert.Equal((true, 12, Faction.Neutral), (pillar.IsObject, pillar.Hp, pillar.Faction));
        Assert.Equal([new GridPos(2, 0)], pillar.Cells);
        Assert.True(pillar.Definition.BattleObject!.LastsAfterCombat);
        Assert.False(battle.State.Map.IsWalkable(new GridPos(2, 0)));
        Assert.Equal(3, battle.State.Ground.CellsWith(GroundState.Rubble).Count);
    }

    [Fact]
    public void StoneWall_RaisesThreeCellsAcross_ThirtyHp_ReplacingTheRubbleUnderIt()
    {
        var battle = Started([".....", ".A...", ".....", "....c"], new FixedDiceRoller(20, 1),
            Caster(TestContent.StoneWall), Foe('c'));

        Assert.True(battle.Use('A', TestContent.StoneWall, new GridPos(2, 1)).IsAccepted);

        var wall = battle.State.UnitAt(new GridPos(2, 1))!;
        Assert.Equal([new GridPos(2, 1), new GridPos(2, 2), new GridPos(2, 0)], wall.Cells);
        Assert.Equal(30, wall.Hp);
        Assert.False(IsRubble(battle, 2, 0)); // its stone was taken, then the wall stood on it
        Assert.True(IsRubble(battle, 1, 1));
    }

    [Fact]
    public void Fracture_BreaksThePillarIntoRubble_AndRollsAgainstUnitsBesideIt()
    {
        // Pillar (turn 1); Fracture (turn 2): the pillar takes 6 + 6 + 2 (destroyed), c is hit for 3 + 3 + 2
        var battle = Started(["A....", "...c."], new FixedDiceRoller(20, 1, 6, 6, 15, 3, 3),
            Caster(TestContent.StonePillar, TestContent.Fracture), Foe('c'));
        battle.Use('A', TestContent.StonePillar, new GridPos(3, 0));
        battle.EndTurn('A');
        battle.EndTurn('c');

        Assert.Equal(ValidationReason.InvalidTarget, battle.Use('A', TestContent.Fracture, 'c').Reason);
        var result = battle.Use('A', TestContent.Fracture, new GridPos(3, 0));

        Assert.True(result.IsAccepted);
        Assert.Null(battle.State.UnitAt(new GridPos(3, 0)));
        Assert.True(IsRubble(battle, 3, 0));
        Assert.Equal(22, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void Bulwark_RaisesDefenseByFour_BeforeAnEnemysShot()
    {
        // c shoots A: d20 14 is a Hit against 12 but a Graze against 16 → half of 4
        var battle = Started(["A...c", "....."], new FixedDiceRoller(20, 1, 14, 4),
            Caster(TestContent.Bulwark), Foe('c'));
        battle.EndTurn('A');

        var result = battle.Use('c', TestContent.Bow, 'A');

        Assert.Contains(result.Events, e => e is DefenseRaised { DefenseBonus: 4 });
        Assert.Contains(result.Events, e => e is AttackRolled { TargetDefense: 16, Outcome: RollOutcome.Graze });
        Assert.Equal(18, battle.UnitOf('A').Hp);
        Assert.False(battle.UnitOf('A').HasReaction);
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
        Assert.True(IsRubble(battle, 0, 0));
    }

    [Fact]
    public void Bulwark_CoversAnAdjacentAlly_ButNotAMeleeAttack()
    {
        var ranged = Started(["Ab..c", "....."], new FixedDiceRoller(20, 1, 1, 14, 4),
            Caster(TestContent.Bulwark), Friend('b'), Foe('c'));
        ranged.EndTurn('A');
        ranged.EndTurn('b');
        var shot = ranged.Use('c', TestContent.Bow, 'b');

        var melee = Started(["A.c..b", "......"], new FixedDiceRoller(20, 1, 1, 14, 4),
            Caster(TestContent.Bulwark), Foe('c'), Friend('b'));
        melee.EndTurn('A');
        melee.EndTurn('b'); // ties go to the Player side first (Rulebook §5.1)
        melee.Move('c', new GridPos(1, 0));
        var strike = melee.Use('c', TestContent.Strike, 'A');

        Assert.Contains(shot.Events, e => e is DefenseRaised);
        Assert.DoesNotContain(strike.Events, e => e is DefenseRaised);
    }
}
