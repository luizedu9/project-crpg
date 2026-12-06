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
/// Water on the ground, Wet and steam (Rulebook §4.9). In maps, <c>,</c> is a wet cell. 'A' is the test mage
/// (Might 2, Finesse 0, Intellect 0, 10 mana); the other letters are 30 HP dummies (Defense 12, Finesse 0). Initiative rolls
/// come first, one per unit in argument order.
/// </summary>
public sealed class WaterTests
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
            Arcwright(TestContent.LabBolt), Foe('c'), Foe('d'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(2, 0)); // into the water: Wet
        battle.EndTurn('c');
        battle.EndTurn('d');
        Assert.True(battle.UnitOf('c').HasCondition(Wet));

        var result = battle.Use('A', TestContent.LabBolt, 'c');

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
        var battle = Started(["A..,c", "...,."], new FixedDiceRoller(20, 1, 15, 3), Arcwright(TestContent.LabBolt), Foe('c'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(3, 0)); // onto the water at (3, 0)
        battle.EndTurn('c');

        battle.Use('A', TestContent.LabBolt, 'c');

        Assert.Equal([new GridPos(3, 1)], battle.State.Water); // the neighbour's water stays
        Assert.Equal(6, battle.State.Steam.Count); // (2..4, 0) and (2..4, 1)
        Assert.Contains(new GridPos(3, 1), battle.State.Steam);
    }

    [Fact]
    public void InTheSteam_AUnitIsBlind_NoRangedAttacksOrSpells_MeleeStillWorks_AndLeavingEndsIt()
    {
        var battle = Started(["A.,c."], new FixedDiceRoller(20, 1, 15, 3), Arcwright(TestContent.LabBolt), Foe('c'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(2, 0));
        battle.EndTurn('c');
        battle.Use('A', TestContent.LabBolt, 'c'); // steam on (1..3, 0): A at (0, 0) is out, c is in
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
            Arcwright(TestContent.LabBolt), Foe('c'), ('B', TestContent.Dummy(hp: 30), P));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(2, 0));
        battle.EndTurn('c');
        battle.EndTurn('B');
        battle.Use('A', TestContent.LabBolt, 'c'); // steam on (1..3, 0)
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
            Arcwright(TestContent.LabBolt), Foe('c'), ('B', TestContent.Dummy(hp: 30), P));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(1, 1));
        battle.EndTurn('c');
        battle.EndTurn('B');
        battle.Use('A', TestContent.LabBolt, 'c');
        battle.EndTurn('A');

        Assert.True(battle.UnitOf('c').HasCondition(Blind));
        Assert.False(LineOfSight.HasLineOfSight(battle.State.Map, new GridPos(1, 1), new GridPos(0, 0)));
        var strike = battle.Use('c', TestContent.Strike, 'B');

        Assert.True(strike.IsAccepted);
        Assert.Contains(strike.Events, e => e is AttackRolled);
    }

    [Fact]
    public void Chilling_AWetTarget_AppliesTwice_StraightToFrostbite()
    {
        var battle = Started(["A.,c"], new FixedDiceRoller(20, 1, 15, 1, 1, 1),
            Arcwright(TestContent.IceGrasp), Foe('c'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(1, 0)); // through the water, next to A
        battle.EndTurn('c');
        Assert.True(battle.UnitOf('c').HasCondition(Wet));

        battle.Use('A', TestContent.IceGrasp, 'c');

        Assert.True(battle.UnitOf('c').HasCondition("frostbite"));
        Assert.False(battle.UnitOf('c').HasCondition("chilled"));
    }

    [Fact]
    public void Flashpoint_BoilsOnlyTheWetCellsItsCasterPicks()
    {
        var battle = Started(["A....,,,.c"], new FixedDiceRoller(20, 1),
            Arcwright(TestContent.Stoke(5), TestContent.Flashpoint), Foe('c'));
        battle.Use('A', TestContent.Stoke(5), new GridPos(0, 0));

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
            Arcwright(TestContent.Stoke(5), TestContent.Flashpoint), Foe('c'));
        battle.Use('A', TestContent.Stoke(5), new GridPos(0, 0));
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
    public void AnObject_RaisedOnWater_TakesItsPlace()
    {
        var battle = Started(["...c", "A,..", ".,.."], new FixedDiceRoller(20, 1),
            Arcwright(TestContent.LabWall()), Foe('c'));

        var raise = battle.Use('A', TestContent.LabWall(), new GridPos(1, 1), new GridPos(1, 2));

        Assert.Contains(raise.Events, e => e is GroundChanged { State: GroundState.Water, Cause: GroundChangeCause.ObjectPlaced, Removed.Count: 2 });
        Assert.Empty(battle.State.Water);
    }

    [Fact]
    public void Setup_RejectsAnAtmosphereSpellWithAKineticCost()
    {
        var kinetic = TestContent.Condense with
        {
            Spell = TestContent.Condense.Spell! with { Cost = new ResourceAndManaCost(EnergyKind.Kinetic, 1, 1) },
        };

        Assert.Throws<ArgumentException>(() => Create(["A.c"], new FixedDiceRoller(), Arcwright(kinetic), Foe('c')));
        Assert.NotNull(Create(["A.c"], new FixedDiceRoller(), Arcwright(TestContent.Condense), Foe('c')));
    }

    private static CommandResult Pair(TestBattle battle, AbilityDefinition spell, char first, char second) =>
        battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), spell.Id, battle.UnitOf(first).Position, battle.UnitOf(second).Position));
}
