using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// The Flow school (Rulebook §4.9): water on the ground and Wet. In maps, <c>,</c> is a wet cell. 'A' is the test mage
/// (Might 2, Finesse 0, Intellect 0, 10 mana); the other letters are 30 HP dummies (Defense 12, Finesse 0). Initiative rolls
/// come first, one per unit in argument order.
/// </summary>
public sealed class FlowTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private const string Wet = "wet";
    private const string Blind = "blind";

    private static (char, UnitDefinition, Faction) Foe(char marker) => (marker, TestContent.Dummy(hp: 30), E);

    private static (char, UnitDefinition, Faction) Arcwright(params AbilityDefinition[] spells) =>
        ('A', TestContent.Arcwright() with { Spells = spells }, P);

    // ---- Phase 1: water on the map

    [Fact]
    public void Water_FromTheSetup_IsOnTheState()
    {
        var battle = Started([".,.c", "A.,."], new FixedDiceRoller(20, 1), Arcwright(), Foe('c'));

        Assert.Equal([new GridPos(1, 0), new GridPos(2, 1)], battle.State.Water);
        Assert.True(battle.State.IsWet(new GridPos(2, 1)));
        Assert.False(battle.State.IsWet(new GridPos(0, 1)));
    }

    [Fact]
    public void Setup_RejectsWaterOnANonWalkableCell()
    {
        var parsed = Grid.TestMap.Parse("A#.c");
        var setup = new BattleSetup(parsed.Map,
            [new UnitPlacement(Id('A'), TestContent.Arcwright(), P, parsed.At('A')),
             new UnitPlacement(Id('c'), TestContent.Dummy(hp: 30), E, parsed.At('c'))],
            Water: [new GridPos(1, 0)]);

        Assert.Throws<ArgumentException>(() => new BattleEngine(setup, new FixedDiceRoller(20, 1)));
    }

    [Fact]
    public void WalkingThroughWater_MakesTheUnitWet_Once()
    {
        var battle = Started(["A,,..c"], new FixedDiceRoller(20, 1), Arcwright(), Foe('c'));

        var result = battle.Move('A', new GridPos(3, 0));

        Assert.True(result.IsAccepted);
        Assert.True(battle.UnitOf('A').HasCondition(Wet));
        Assert.Single(result.Events.OfType<ConditionApplied>(), e => e.ConditionId == Wet);
    }

    [Fact]
    public void WalkingOnDryCells_LeavesTheUnitDry()
    {
        var battle = Started(["A..,.c"], new FixedDiceRoller(20, 1), Arcwright(), Foe('c'));

        battle.Move('A', new GridPos(2, 0));

        Assert.False(battle.UnitOf('A').HasCondition(Wet));
    }

    [Fact]
    public void Wet_WearsOffTwoOwnTurnsAfterLeavingTheWater()
    {
        var battle = Started(["A,...c"], new FixedDiceRoller(20, 1), Arcwright(), Foe('c'));
        battle.Move('A', new GridPos(2, 0)); // through the water, out of it
        battle.EndTurn('A'); // applied this turn: doesn't count
        battle.EndTurn('c');
        battle.EndTurn('A');
        battle.EndTurn('c');

        Assert.True(battle.UnitOf('A').HasCondition(Wet));
        battle.EndTurn('A');
        Assert.False(battle.UnitOf('A').HasCondition(Wet));
    }

    [Fact]
    public void StandingInWater_KeepsTheUnitWet()
    {
        var battle = Started(["A,...c"], new FixedDiceRoller(20, 1), Arcwright(), Foe('c'));
        battle.Move('A', new GridPos(1, 0));
        for (var i = 0; i < 4; i++)
        {
            battle.EndTurn('A');
            battle.EndTurn('c');
        }

        Assert.True(battle.UnitOf('A').HasCondition(Wet));
    }

    // ---- Phase 2: the bridge to the other schools

    [Fact]
    public void ArcDischarge_JumpsThroughAWetEnemy_WhichStaysWet()
    {
        var battle = Started(["A..c.d"], new FixedDiceRoller(20, 1, 1, 20, 15, 3, 3, 15, 4),
            Arcwright(TestContent.SoakField(0), TestContent.ArcDischarge), Foe('c'), Foe('d'));
        battle.Use('A', TestContent.SoakField(0), new GridPos(5, 0));

        var result = battle.Use('A', TestContent.ArcDischarge, 'c');

        Assert.Equal([new LightningJumped(Id('c'), Id('d'))], result.Events.OfType<LightningJumped>());
        Assert.Equal(24, battle.UnitOf('d').Hp); // its own roll: 1d6 + Might
        Assert.True(battle.UnitOf('d').HasCondition(Wet));
    }

    [Fact]
    public void ConduitLine_AcceptsWetEnds()
    {
        var battle = Started(["A.c..d"], new FixedDiceRoller(20, 1, 1, 20, 20, 15, 5, 15, 5),
            Arcwright(TestContent.SoakField(2), TestContent.ConduitLine), Foe('c'), Foe('d'));
        battle.Use('A', TestContent.SoakField(2), new GridPos(4, 0)); // c and d

        var result = Pair(battle, TestContent.ConduitLine, 'c', 'd');

        Assert.True(result.IsAccepted);
        Assert.Equal([7, 7], result.Events.OfType<DamageDealt>().Select(d => d.Amount));
        Assert.True(battle.UnitOf('c').HasCondition(Wet));
    }

    [Fact]
    public void Fire_DriesAWetTarget_AndBoilsItsWaterIntoSteam_ThatBlocksSight_ForTwoRoundEnds()
    {
        var battle = Started(["A.,cd"], new FixedDiceRoller(20, 1, 1, 15, 3),
            Arcwright(TestContent.ThermalBolt), Foe('c'), Foe('d'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(2, 0)); // into the water: Wet
        battle.EndTurn('c');
        battle.EndTurn('d');
        Assert.True(battle.UnitOf('c').HasCondition(Wet));

        var result = battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.False(battle.UnitOf('c').HasCondition(Wet));
        Assert.Empty(battle.State.Water);
        Assert.Equal([new GridPos(1, 0), new GridPos(2, 0), new GridPos(3, 0)], battle.State.Steam); // a 3×3 cloud
        Assert.Contains(result.Events, e => e is AreaEffectChanged { Effect: AreaEffect.Steam, Added.Count: 3 });
        Assert.False(LineOfSight.HasLineOfSight(battle.State.Map, new GridPos(0, 0), new GridPos(4, 0)));
        Assert.True(battle.State.Map.IsWalkable(new GridPos(2, 0)));

        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.EndTurn('d'); // first round end: the steam stays

        Assert.Equal(3, battle.State.Steam.Count);
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.EndTurn('d'); // second round end: it clears

        Assert.Empty(battle.State.Steam);
        Assert.True(LineOfSight.HasLineOfSight(battle.State.Map, new GridPos(0, 0), new GridPos(4, 0)));
        Assert.False(battle.UnitOf('c').HasCondition(Blind));
    }

    [Fact]
    public void Steam_DriesOnlyTheBoiledCell_ButCoversItsNeighbours()
    {
        var battle = Started(["A..,c", "...,."], new FixedDiceRoller(20, 1, 15, 3), Arcwright(TestContent.ThermalBolt), Foe('c'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(3, 0)); // onto the water at (3, 0)
        battle.EndTurn('c');

        battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Equal([new GridPos(3, 1)], battle.State.Water); // the neighbour's water stays
        Assert.Equal(6, battle.State.Steam.Count); // (2..4, 0) and (2..4, 1)
        Assert.Contains(new GridPos(3, 1), battle.State.Steam);
    }

    [Fact]
    public void InTheSteam_AUnitIsBlind_NoRangedAttacksOrSpells_MeleeStillWorks_AndLeavingEndsIt()
    {
        var battle = Started(["A.,c."], new FixedDiceRoller(20, 1, 15, 3), Arcwright(TestContent.ThermalBolt), Foe('c'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(2, 0));
        battle.EndTurn('c');
        battle.Use('A', TestContent.ThermalBolt, 'c'); // steam on (1..3, 0): A at (0, 0) is out, c is in
        battle.EndTurn('A');

        Assert.True(battle.UnitOf('c').HasCondition(Blind));
        Assert.False(battle.UnitOf('A').HasCondition(Blind));
        Assert.Equal(ValidationReason.Blinded, battle.Use('c', TestContent.Bow, new GridPos(0, 0)).Reason);
        var area = battle.Engine.GetTargetingArea(Id('c'), TestContent.Bow.Id);
        Assert.Empty(area.VisibleCells); // every range cell shows as blocked
        Assert.NotEmpty(area.BlockedCells);
        Assert.Empty(area.ValidTargets);
        Assert.True(battle.Engine.Validate(new UseAbilityCommand(Id('c'), TestContent.Strike.Id, new GridPos(1, 0)))
            .Reason != ValidationReason.Blinded);

        var walk = battle.Move('c', new GridPos(4, 0)); // out of the steam

        Assert.Contains(walk.Events, e => e is ConditionRemoved { ConditionId: Blind });
        Assert.False(battle.UnitOf('c').HasCondition(Blind));
    }

    [Fact]
    public void WalkingIntoTheSteam_Blinds_AndAUnitThatSpendsItsTurnThere_StaysBlind()
    {
        var battle = Started(["A.,..c.B"], new FixedDiceRoller(20, 2, 1, 15, 3),
            Arcwright(TestContent.ThermalBolt), Foe('c'), ('B', TestContent.Dummy(hp: 30), P));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(2, 0));
        battle.EndTurn('c');
        battle.EndTurn('B');
        battle.Use('A', TestContent.ThermalBolt, 'c'); // steam on (1..3, 0)
        battle.Move('A', new GridPos(1, 0));

        Assert.True(battle.UnitOf('A').HasCondition(Blind));
        battle.EndTurn('A');
        battle.EndTurn('c'); // c's turn started and ended in the steam

        Assert.True(battle.UnitOf('c').HasCondition(Blind));
        battle.EndTurn('B'); // first round end: the steam stays
        battle.EndTurn('A'); // A spent a whole turn in the steam

        Assert.True(battle.UnitOf('A').HasCondition(Blind));
        battle.EndTurn('c');
        battle.EndTurn('B'); // second round end: the steam clears
        Assert.False(battle.UnitOf('A').HasCondition(Blind) || battle.UnitOf('c').HasCondition(Blind));
    }

    [Fact]
    public void SteamNeverBlocksMelee_ABlindUnitStrikesDiagonally()
    {
        // c steps onto the water at (1, 1); A's fire boils it: steam on (0..2, 0..2), so B at (0, 0) is diagonal to c
        // with both corner cells in steam.
        // (the fourth roll: A's unarmed opportunity attack as c walks off misses)
        var battle = Started(["B....", ".,.c.", "....A"], new FixedDiceRoller(20, 2, 1, 1, 15, 3, 15, 2),
            Arcwright(TestContent.ThermalBolt), Foe('c'), ('B', TestContent.Dummy(hp: 30), P));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(1, 1));
        battle.EndTurn('c');
        battle.EndTurn('B');
        battle.Use('A', TestContent.ThermalBolt, 'c');
        battle.EndTurn('A');

        Assert.True(battle.UnitOf('c').HasCondition(Blind));
        Assert.False(LineOfSight.HasLineOfSight(battle.State.Map, new GridPos(1, 1), new GridPos(0, 0)));
        var strike = battle.Use('c', TestContent.Strike, 'B');

        Assert.True(strike.IsAccepted);
        Assert.Contains(strike.Events, e => e is AttackRolled);
    }

    [Fact]
    public void Cold_OnAWetTarget_BitesOneDeeper()
    {
        var battle = Started(["A.,c"], new FixedDiceRoller(20, 1, 15, 1, 1),
            Arcwright(TestContent.IceGrasp), Foe('c'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(1, 0)); // through the water, next to A
        battle.EndTurn('c');

        battle.Use('A', TestContent.IceGrasp, 'c');

        Assert.Equal(-3 - 1, battle.UnitOf('c').Thermal.Value);
    }

    [Fact]
    public void Flashpoint_BoilsOnlyTheWetCellsItsCasterPicks()
    {
        var battle = Started(["A....,,,.c"], new FixedDiceRoller(20, 1),
            Arcwright(TestContent.Warm(4), TestContent.Flashpoint), Foe('c'));
        battle.Use('A', TestContent.Warm(4), new GridPos(0, 0));

        var cast = battle.Engine.Execute(
            new UseAbilityCommand(Id('A'), TestContent.Flashpoint.Id, new GridPos(6, 0), Chosen: [new GridPos(7, 0)]));

        Assert.True(cast.IsAccepted, cast.Reason.ToString());
        Assert.Equal(Enumerable.Range(6, 3).Select(x => new GridPos(x, 0)), battle.State.Steam); // (7, 0) and beside it
        Assert.Equal([new GridPos(5, 0), new GridPos(6, 0)], battle.State.Water);
    }

    [Fact]
    public void Flashpoint_WithNoPick_BoilsNothing_AndRefusesBadPicks()
    {
        var battle = Started(["A....,,,.c"], new FixedDiceRoller(20, 1),
            Arcwright(TestContent.Warm(4), TestContent.Flashpoint), Foe('c'));
        battle.Use('A', TestContent.Warm(4), new GridPos(0, 0));
        UseAbilityCommand Cast(params GridPos[] chosen) =>
            new(Id('A'), TestContent.Flashpoint.Id, new GridPos(6, 0), Chosen: chosen);

        Assert.Equal(ValidationReason.InvalidChosenCell,
            battle.Engine.Validate(Cast(new GridPos(5, 0), new GridPos(6, 0), new GridPos(7, 0))).Reason); // more than 2
        Assert.Equal(ValidationReason.InvalidChosenCell, battle.Engine.Validate(Cast(new GridPos(4, 0))).Reason); // outside
        Assert.Equal(ValidationReason.InvalidChosenCell, battle.Engine.Validate(Cast(new GridPos(6, 0), new GridPos(6, 0))).Reason);
        Assert.Equal([new GridPos(5, 0), new GridPos(6, 0), new GridPos(7, 0)],
            battle.Engine.GetChoosableCells(Id('A'), TestContent.Flashpoint.Id, new GridPos(6, 0)));

        battle.Engine.Execute(Cast());

        Assert.Empty(battle.State.Steam);
        Assert.Equal(3, battle.State.Water.Count);
    }

    [Fact]
    public void CryoBarrier_FreezesTheWaterUnderIt_AndMeltsBackIntoWater()
    {
        var battle = Started(["...c", "A,..", ".,.."], new FixedDiceRoller(20, 1),
            Arcwright(TestContent.LabCryoBarrier(startThermal: -1)), Foe('c'));

        var raise = battle.Use('A', TestContent.LabCryoBarrier(startThermal: -1), new GridPos(1, 1));

        Assert.Contains(raise.Events, e => e is GroundChanged { State: GroundState.Water, Cause: GroundChangeCause.ObjectPlaced, Removed.Count: 2 });
        Assert.Empty(battle.State.Water);
        battle.EndTurn('A');
        battle.EndTurn('c'); // round end: the wall warms to 0 and melts

        Assert.Equal([new GridPos(1, 0), new GridPos(1, 1), new GridPos(1, 2)], battle.State.Water);
    }

    // ---- Phase 3: air

    [Fact]
    public void Gust_Deals1d4PlusMight_AndPushesEveryUnitInTheConeOneCellAway_FarthestFirst_CoolingTheCasterOnce()
    {
        // a roll per unit, farthest first: d 15 then damage 2; c 15 then damage 2
        var battle = Started(["A.cd..."], new FixedDiceRoller(20, 1, 1, 15, 2, 15, 2),
            Arcwright(TestContent.Gust), Foe('c'), Foe('d'));

        var result = battle.Use('A', TestContent.Gust, new GridPos(3, 0));

        Assert.Equal([Id('d'), Id('c')], result.Events.OfType<UnitPushed>().Select(p => p.Unit));
        Assert.Equal((new GridPos(3, 0), new GridPos(4, 0)), (battle.UnitOf('c').Position, battle.UnitOf('d').Position));
        Assert.Equal([4, 4], result.Events.OfType<DamageDealt>().Select(d => d.Amount));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
        Assert.Equal(-1, battle.UnitOf('A').Thermal.Value); // once per cast, not per unit
    }

    [Fact]
    public void Gust_IntoAWall_CollisionIs1d4_WithoutMight()
    {
        var battle = Started(["A.c#"], new FixedDiceRoller(20, 1, 15, 1, 3), Arcwright(TestContent.Gust), Foe('c'));

        battle.Use('A', TestContent.Gust, 'c');

        Assert.Equal(24, battle.UnitOf('c').Hp); // 1 + 2 from the gust, 3 from the wall
    }

    [Fact]
    public void Gust_PushesOnAGraze_Too_ForHalfDamage()
    {
        var battle = Started(["A.c.."], new FixedDiceRoller(20, 1, 10, 4), Arcwright(TestContent.Gust), Foe('c'));

        battle.Use('A', TestContent.Gust, 'c');

        Assert.Equal(27, battle.UnitOf('c').Hp);
        Assert.Equal(new GridPos(3, 0), battle.UnitOf('c').Position);
    }

    [Fact]
    public void Gust_IntoWater_MakesTheUnitWet()
    {
        var battle = Started(["A.c,"], new FixedDiceRoller(20, 1, 15, 1), Arcwright(TestContent.Gust), Foe('c'));

        battle.Use('A', TestContent.Gust, 'c');

        Assert.True(battle.UnitOf('c').HasCondition(Wet));
    }

    [Fact]
    public void Gust_BlowsAwayTheSmokeInItsCone()
    {
        var battle = Started(["A.++..c"], new FixedDiceRoller(20, 1), Arcwright(TestContent.Gust), Foe('c'));

        var result = battle.Use('A', TestContent.Gust, new GridPos(1, 0));

        Assert.True(result.IsAccepted);
        Assert.Empty(battle.State.AreaEffects.CellsWith(AreaEffect.Smoke));
        Assert.Contains(result.Events, e => e is AreaEffectChanged { Effect: AreaEffect.Smoke, Removed.Count: 2 });
    }

    [Fact]
    public void Gust_BlowsAwayTheSteamInItsCone()
    {
        var flashpoint = TestContent.Flashpoint with { Spell = TestContent.Flashpoint.Spell! with { Cost = new ManaCost(0) }, Tokens = 0 };
        var gust = TestContent.Gust with { Cost = AbilityCost.Tokens };
        var battle = Started(["A..,,..c"], new FixedDiceRoller(20, 1), Arcwright(flashpoint, gust), Foe('c'));
        battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), flashpoint.Id, new GridPos(4, 0), Chosen: [new GridPos(3, 0), new GridPos(4, 0)])); // steam (2..5, 0)

        var result = battle.Use('A', gust, new GridPos(1, 0)); // aimed at the near cell: the steam hides the rest

        Assert.True(result.IsAccepted);
        Assert.Equal([new GridPos(4, 0), new GridPos(5, 0)], battle.State.Steam); // 4+ cells away: out of the cone
        Assert.Contains(result.Events, e => e is AreaEffectChanged { Effect: AreaEffect.Steam, Removed.Count: 2 });
    }

    [Fact]
    public void Gust_ClearsItsWholeCone_EvenWhenSteamBesideItWouldHideTheSides()
    {
        // Water at (2, 4) boils: steam on (1..3, 3..5). A at (2, 6) gusts north: its cone is (2, 5), (1..3, 4),
        // (1..3, 3). The steam beside the cone's first cell, (1, 5) and (3, 5), used to hide the cone's sides.
        var flashpoint = TestContent.Flashpoint with { Spell = TestContent.Flashpoint.Spell! with { Cost = new ManaCost(0) }, Tokens = 0 };
        var gust = TestContent.Gust with { Cost = AbilityCost.Tokens };
        var battle = Started(["....c", ".....", ".....", ".....", "..,..", ".....", "..A.."], new FixedDiceRoller(20, 1),
            Arcwright(flashpoint, gust), Foe('c'));
        battle.Engine.Execute(new UseAbilityCommand(Id('A'), flashpoint.Id, new GridPos(2, 3), Chosen: [new GridPos(2, 4)]));
        Assert.Equal(9, battle.State.Steam.Count);

        battle.Use('A', gust, new GridPos(2, 5));

        Assert.Equal([new GridPos(1, 5), new GridPos(3, 5)], battle.State.Steam); // only what lies outside the cone
    }

    [Fact]
    public void Slipstream_LetsAnAllyWalkAwayWithoutOpportunityAttacks()
    {
        var battle = Started(["A.Bc", "...."], new FixedDiceRoller(20, 10, 1),
            Arcwright(TestContent.Slipstream), ('B', TestContent.Dummy(hp: 30), P), Foe('c'));
        battle.Use('A', TestContent.Slipstream, 'B');
        battle.EndTurn('A');

        var result = battle.Move('B', new GridPos(0, 1));

        Assert.True(result.IsAccepted);
        Assert.Empty(result.Events.OfType<OpportunityAttackMade>());
        Assert.True(battle.UnitOf('B').HasCondition("slipstream"));
        battle.EndTurn('B');
        battle.EndTurn('c');
        Assert.True(battle.UnitOf('B').HasCondition("slipstream")); // an ally's spell aimed at B: A's turns count
        battle.EndTurn('A');
        Assert.False(battle.UnitOf('B').HasCondition("slipstream"));
    }

    [Fact]
    public void Condense_WetsADryCell_EvenUnderAnEnemy_SoakingItAtOnce_WithoutARoll_AndWarmsTheCaster()
    {
        var battle = Started(["A.c", "..."], new FixedDiceRoller(20, 1), Arcwright(TestContent.Condense), Foe('c'));

        var result = battle.Use('A', TestContent.Condense, 'c');

        Assert.True(result.IsAccepted);
        Assert.True(battle.State.IsWet(new GridPos(2, 0)));
        Assert.True(battle.UnitOf('c').HasCondition(Wet)); // at once, not at its turn start
        Assert.Empty(result.Events.OfType<AttackRolled>());
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
        Assert.Equal(2, battle.UnitOf('A').Thermal.Value);
    }

    [Fact]
    public void Condense_AlsoWetsUpToTwoPickedDryCellsBesideTheTarget()
    {
        var battle = Started(["A..c", "...,", "#..."], new FixedDiceRoller(20, 1), Arcwright(TestContent.Condense), Foe('c'));
        var target = new GridPos(2, 1);

        Assert.Equal(
            [new GridPos(1, 0), new GridPos(2, 0), new GridPos(3, 0), new GridPos(1, 1), new GridPos(1, 2),
                new GridPos(2, 2), new GridPos(3, 2)],
            battle.Engine.GetChoosableCells(Id('A'), TestContent.Condense.Id, target)); // not the wet (3, 1)
        Assert.Equal(2, battle.Engine.GetMaxChosenCells(Id('A'), TestContent.Condense.Id));
        Assert.Equal(ValidationReason.InvalidChosenCell, battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), TestContent.Condense.Id, target, Chosen: [new GridPos(1, 0), new GridPos(2, 0), new GridPos(3, 0)])).Reason);
        Assert.Equal(ValidationReason.InvalidChosenCell, battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), TestContent.Condense.Id, target, Chosen: [new GridPos(0, 0)])).Reason);

        var result = battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), TestContent.Condense.Id, target, Chosen: [new GridPos(1, 1), new GridPos(2, 2)]));

        Assert.True(result.IsAccepted);
        Assert.Equal([new GridPos(1, 1), new GridPos(2, 1), new GridPos(3, 1), new GridPos(2, 2)], battle.State.Water);
    }

    [Theory]
    [InlineData(1, 0)] // already wet
    [InlineData(0, 1)] // a wall
    [InlineData(2, 0)] // ice
    public void Condense_NeedsADryWalkableCell(int x, int y)
    {
        var battle = Started(["A,=c", "#..."], new FixedDiceRoller(20, 1), Arcwright(TestContent.Condense), Foe('c'));

        Assert.Equal(ValidationReason.InvalidTarget, battle.Use('A', TestContent.Condense, new GridPos(x, y)).Reason);
    }

    [Fact]
    public void Setup_RejectsAFlowSpellWithAKineticCost_ButAcceptsAThermalConsequence()
    {
        var kinetic = TestContent.Gust with
        {
            Spell = TestContent.Gust.Spell! with { Cost = new ResourceAndManaCost(EnergyKind.Kinetic, 1, 1) },
        };

        Assert.Throws<ArgumentException>(() => Create(["A.c"], new FixedDiceRoller(), Arcwright(kinetic), Foe('c')));
        Assert.NotNull(Create(["A.c"], new FixedDiceRoller(), Arcwright(TestContent.Gust, TestContent.Freeze), Foe('c')));
    }

    [Fact]
    public void Boil_TurnsAWetCellIntoSteam_WithoutARoll_AndCoolsTheCaster()
    {
        var battle = Started(["A..,.c"], new FixedDiceRoller(20, 1), Arcwright(TestContent.Boil), Foe('c'));

        var result = battle.Use('A', TestContent.Boil, new GridPos(3, 0));

        Assert.True(result.IsAccepted);
        Assert.Empty(battle.State.Water);
        Assert.Equal([new GridPos(2, 0), new GridPos(3, 0), new GridPos(4, 0)], battle.State.Steam);
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
        Assert.Equal(-2, battle.UnitOf('A').Thermal.Value);
    }

    [Fact]
    public void Boil_NeedsAWetCell()
    {
        var battle = Started(["A..,.c"], new FixedDiceRoller(20, 1), Arcwright(TestContent.Boil), Foe('c'));

        Assert.Equal(ValidationReason.InvalidTarget, battle.Use('A', TestContent.Boil, new GridPos(2, 0)).Reason);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
    }

    // ---- Phase 4: water

    [Fact]
    public void WaterLash_TakesTheNearestWater_Deals1d8PlusMight_WetsTheTarget_AndTheWaterLandsUnderIt()
    {
        var battle = Started(["A,..c"], new FixedDiceRoller(20, 1, 15, 5), Arcwright(TestContent.WaterLash), Foe('c'));

        var result = battle.Use('A', TestContent.WaterLash, 'c');

        Assert.Equal(7, result.Events.OfType<DamageDealt>().Single().Amount);
        Assert.True(battle.UnitOf('c').HasCondition(Wet));
        Assert.Equal([new GridPos(4, 0)], battle.State.Water);
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
        Assert.Equal(
            [GroundChangeCause.Cost, GroundChangeCause.Spell], result.Events.OfType<GroundChanged>().Select(w => w.Cause));
    }

    [Fact]
    public void WaterLash_ThatMisses_IsPaid_AndItsWaterStillLands_SoakingTheTarget()
    {
        var battle = Started(["A,..c"], new FixedDiceRoller(20, 1, 1), Arcwright(TestContent.WaterLash), Foe('c'));

        battle.Use('A', TestContent.WaterLash, 'c');

        Assert.True(battle.UnitOf('c').HasCondition(Wet)); // the water lands under it
        Assert.Equal([new GridPos(4, 0)], battle.State.Water);
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void AWaterSpell_WithNoWaterWithinThree_IsRefused_AndCostsNothing()
    {
        var battle = Started(["A...,c"], new FixedDiceRoller(20, 1), Arcwright(TestContent.WaterLash), Foe('c'));

        Assert.Equal(ValidationReason.NotEnoughWater, battle.Use('A', TestContent.WaterLash, 'c').Reason);
        Assert.Equal(ValidationReason.NotEnoughWater, battle.Engine.PreviewCost(Id('A'), TestContent.WaterLash.Id)!.Reason);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
        Assert.Equal([new GridPos(4, 0)], battle.State.Water);
    }

    [Fact]
    public void WaterSources_AreNearestFirst_ThenRow_ThenColumn()
    {
        var battle = Started([".,..c", ",A,..", "....,"], new FixedDiceRoller(20, 1), Arcwright(), Foe('c'));

        Assert.Equal(
            [new GridPos(1, 0), new GridPos(0, 1), new GridPos(2, 1), new GridPos(4, 2)],
            WaterAndManaCost.Sources(battle.State, new GridPos(1, 1)));
    }

    [Fact]
    public void Water_LandingOnAWetCell_SpillsToTheFirstDryNeighbour()
    {
        var battle = Started(["A,.c,."], new FixedDiceRoller(20, 1, 15, 5), Arcwright(TestContent.WaterLash), Foe('c'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(4, 0)); // onto the wet cell
        battle.EndTurn('c');

        battle.Use('A', TestContent.WaterLash, 'c');

        Assert.Equal([new GridPos(3, 0), new GridPos(4, 0)], battle.State.Water);
    }

    [Fact]
    public void TidalWave_WetsAndSlidesEveryUnitInTheCone_AwayFromTheCaster_AndTheWaterLandsOnTheFarEdge()
    {
        var battle = Started(["A.cd..", ",,,..."], new FixedDiceRoller(20, 1, 1, 15, 15),
            Arcwright(TestContent.TidalWave), Foe('c'), Foe('d'));

        var result = battle.Use('A', TestContent.TidalWave, new GridPos(1, 0));

        Assert.True(result.IsAccepted);
        Assert.Equal([Id('d'), Id('c')], result.Events.OfType<UnitPushed>().Select(p => p.Unit));
        Assert.Equal((new GridPos(4, 0), new GridPos(5, 0)), (battle.UnitOf('c').Position, battle.UnitOf('d').Position));
        Assert.True(battle.UnitOf('c').HasCondition(Wet) && battle.UnitOf('d').HasCondition(Wet));

        // the far edge is (3, 0) (the center line), then (3, 1); the third water spills beside its destination
        Assert.Equal([new GridPos(2, 0), new GridPos(3, 0), new GridPos(3, 1)], battle.State.Water);
        Assert.Equal(7, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void TidalWave_NeedsThreeWater()
    {
        var battle = Started(["A.c...", ",,...."], new FixedDiceRoller(20, 1), Arcwright(TestContent.TidalWave), Foe('c'));

        Assert.Equal(ValidationReason.NotEnoughWater, battle.Use('A', TestContent.TidalWave, new GridPos(1, 0)).Reason);
    }

    [Fact]
    public void TidalWave_SlidesOneCellOnAGraze_AndAUnitStoppedByAWall_Takes1d6PlusMight()
    {
        var grazed = Started(["A.c...", ",,,..."], new FixedDiceRoller(20, 1, 10), Arcwright(TestContent.TidalWave), Foe('c'));
        grazed.Use('A', TestContent.TidalWave, new GridPos(1, 0));
        Assert.Equal(new GridPos(3, 0), grazed.UnitOf('c').Position);

        var walled = Started(["A.c#", ",,,."], new FixedDiceRoller(20, 1, 15, 3), Arcwright(TestContent.TidalWave), Foe('c'));
        walled.Use('A', TestContent.TidalWave, new GridPos(1, 0));
        Assert.Equal(25, walled.UnitOf('c').Hp);
    }

    [Fact]
    public void DrawWater_HaulsUpToTwoWater_ToADryCell_ForOneToken()
    {
        var battle = Started(["A...c", ",,..."], new FixedDiceRoller(20, 1), Arcwright(TestContent.DrawWater), Foe('c'));

        var result = battle.Use('A', TestContent.DrawWater, new GridPos(3, 0));

        Assert.True(result.IsAccepted);
        Assert.Equal([new GridPos(2, 0), new GridPos(3, 0)], battle.State.Water); // unpicked: the first dry neighbour
        Assert.Equal(2, battle.UnitOf('A').Resources.Tokens);
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void DrawWater_TheSecondWater_LandsOnTheDryCellPickedBesideTheTarget()
    {
        var battle = Started(["A...c", ",,..."], new FixedDiceRoller(20, 1), Arcwright(TestContent.DrawWater), Foe('c'));
        Assert.Equal(1, battle.Engine.GetMaxChosenCells(Id('A'), TestContent.DrawWater.Id));
        Assert.Equal(ValidationReason.InvalidChosenCell, battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), TestContent.DrawWater.Id, new GridPos(3, 0), Chosen: [new GridPos(1, 0)])).Reason);

        battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), TestContent.DrawWater.Id, new GridPos(3, 0), Chosen: [new GridPos(4, 1)]));

        Assert.Equal([new GridPos(3, 0), new GridPos(4, 1)], battle.State.Water);
    }

    [Fact]
    public void DrawWater_TakesWhatThereIs_AndNeedsADryTarget()
    {
        var battle = Started(["A...,c", ",....."], new FixedDiceRoller(20, 1), Arcwright(TestContent.DrawWater), Foe('c'));

        Assert.Equal(ValidationReason.InvalidTarget, battle.Use('A', TestContent.DrawWater, new GridPos(4, 0)).Reason);
        Assert.Equal(0, battle.Engine.GetMaxChosenCells(Id('A'), TestContent.DrawWater.Id)); // one water: nothing to pick
        battle.Use('A', TestContent.DrawWater, new GridPos(2, 0)); // only (0, 1) is within 3

        Assert.Equal([new GridPos(2, 0), new GridPos(4, 0)], battle.State.Water);
    }

    [Fact]
    public void Freeze_TurnsTheAreasWetCellsToIce_PinsAUnitOnOneOnAHit_AndWarmsTheCaster()
    {
        var battle = Started(["A...c.", "..,,,."], new FixedDiceRoller(20, 1, 15), Arcwright(TestContent.Freeze), Foe('c'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(4, 1)); // onto the water
        battle.EndTurn('c');

        var result = battle.Use('A', TestContent.Freeze, new GridPos(3, 1));

        Assert.True(result.IsAccepted);
        Assert.Empty(battle.State.Water);
        Assert.Equal(
            [new GridPos(2, 1), new GridPos(3, 1), new GridPos(4, 1)], battle.State.Ground.CellsWith(GroundState.Ice));
        Assert.True(battle.UnitOf('c').HasCondition("pinned"));
        Assert.True(battle.UnitOf('c').HasCondition(Wet)); // ice removes no one's Wet
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
        Assert.Equal(2, battle.UnitOf('A').Thermal.Value);
    }

    [Fact]
    public void Freeze_IgnoresUnitsOnDryCells_AndBuoyantUnits()
    {
        var buoyant = TerrainTests.Give("buoyant");
        var battle = Started(["A.d.c.", "..,,,."], new FixedDiceRoller(20, 1, 1),
            Arcwright(TestContent.Freeze, buoyant), Foe('c'), Foe('d'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(4, 1));
        battle.EndTurn('c');
        battle.EndTurn('d');
        battle.Use('A', buoyant, 'c');

        var result = battle.Use('A', TestContent.Freeze, new GridPos(3, 1)); // d stands on a dry cell of the area

        Assert.True(result.IsAccepted);
        Assert.Empty(result.Events.OfType<AttackRolled>());
        Assert.False(battle.UnitOf('c').HasCondition("pinned"));
        Assert.False(battle.UnitOf('d').HasCondition("pinned"));
    }

    [Fact]
    public void Quench_CancelsTheHeatOfASpellOnAnAlly_WetsIt_ItsWaterLandsUnderIt_AndWarmsTheReactor()
    {
        var pyromancer = TestContent.Arcwright() with { Spells = [TestContent.ThermalBolt] };
        var battle = Started(["A.B...c", ",......"], new FixedDiceRoller(1, 1, 20, 15, 3),
            Arcwright(TestContent.Quench), ('B', TestContent.Dummy(hp: 30), P), ('c', pyromancer, E));

        var result = battle.Use('c', TestContent.ThermalBolt, 'B');

        Assert.Contains(result.Events, e => e is ReactionUsed { Reactor.Value: "A" });
        Assert.Equal(25, battle.UnitOf('B').Hp);
        Assert.Equal(0, battle.UnitOf('B').Thermal.Value);
        Assert.True(battle.UnitOf('B').HasCondition(Wet));
        Assert.Equal([new GridPos(2, 0)], battle.State.Water);
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
        Assert.Equal(1, battle.UnitOf('A').Thermal.Value);
    }

    [Fact]
    public void Quench_StillLetsTheOilUnderTheTargetIgnite()
    {
        var pyromancer = TestContent.Arcwright() with { Spells = [TestContent.ThermalBolt] };
        var battle = Started(["AB&...c", ",......"], new FixedDiceRoller(1, 20, 10, 15, 3),
            Arcwright(TestContent.Quench), ('B', TestContent.Dummy(hp: 30), P), ('c', pyromancer, E));
        battle.Move('B', new GridPos(2, 0)); // onto the oil
        battle.EndTurn('B');

        var result = battle.Use('c', TestContent.ThermalBolt, 'B');

        Assert.Contains(result.Events, e => e is ReactionUsed { Reactor.Value: "A" });
        Assert.Equal(0, battle.UnitOf('B').Thermal.Value);
        Assert.True(battle.State.Ground.Has(new GridPos(2, 0), GroundState.Burning));
    }

    private static CommandResult Pair(TestBattle battle, AbilityDefinition spell, char first, char second) =>
        battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), spell.Id, battle.UnitOf(first).Position, battle.UnitOf(second).Position));
}
