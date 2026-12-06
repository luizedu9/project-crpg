using Crpg.Core.Abilities;
using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Downed and Unconscious heroes, Bleeding, Stabilize, Administer, the Rousing Draught and getting up (Rulebook §3.3).</summary>
public sealed class DownedTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly AbilityDefinition Stabilize = RulesConfig.Default.Stabilize;
    private static readonly AbilityDefinition Administer = RulesConfig.Default.Administer;

    private static readonly ConsumableDefinition MinorSalve = Salve("vitality_salve_minor", "1d4");
    private static readonly ConsumableDefinition StandardSalve = Salve("vitality_salve_standard", "2d4");

    /// <summary>A 3 HP hero: one Strike (19 to hit, d6 1 → 3) downs it.</summary>
    private static readonly UnitDefinition Frail = TestContent.Dummy(hp: 3) with { Items = [new ItemStack(MinorSalve)] };

    /// <summary>A one-token strike, so g can hit a hero again in the same turn (these tests are about Downed, not cost).</summary>
    private static readonly AbilityDefinition CheapStrike = TestContent.Strike with { Tokens = 1 };

    private static readonly UnitDefinition Striker = TestContent.Dummy(abilities: CheapStrike);

    private static readonly ConsumableDefinition Draught = new("rousing_draught", "Rousing Draught", [new RouseEffect()]);

    private static ConsumableDefinition Salve(string id, string heal) =>
        new(id, id, [new HealEffect(DiceExpression.Parse(heal))]) { Cost = new ItemUseCost(Tokens: 1) };

    /// <summary>
    /// g (initiative 20) strikes A (10) down; B (5) stands beside A. Extra dice follow the strike.
    /// </summary>

    private static (TestBattle Battle, IReadOnlyList<IBattleEvent> Events) Downed(
        UnitDefinition? helper = null, params int[] more)
    {
        var battle = Started(["gAB"], new FixedDiceRoller([20, 10, 5, 19, 1, .. more]),
            ('g', Striker, E), ('A', Frail, P), ('B', helper ?? TestContent.Dummy(), P));
        var result = battle.Use('g', TestContent.Strike, 'A');
        Assert.True(result.IsAccepted, result.Reason.ToString());
        return (battle, result.Events);
    }

    [Fact]
    public void AHeroAtZeroHp_IsDowned_KeepsItsCellItemsAndTurn_AndTheBattleGoesOn()
    {
        var (battle, events) = Downed();
        var hero = battle.UnitOf('A');

        Assert.Contains(new UnitDowned(Id('A'), 3), events);
        Assert.DoesNotContain(events, e => e is UnitDefeated or ItemsDropped);
        Assert.True(hero.IsDowned);
        Assert.False(hero.IsAlive);
        Assert.Equal(hero, battle.State.UnitAt(hero.Position)); // still blocks its cell
        Assert.Contains(Id('A'), battle.State.TurnOrder);
        Assert.Equal(new[] { MinorSalve.Id }, hero.Inventory.Bag.Select(s => s.Id));
        Assert.Equal(0, hero.ForcedMovement(3)); // can't be shoved or pulled
        Assert.Equal(BattlePhase.InProgress, battle.State.Phase);
    }

    [Fact]
    public void AtItsTurnStart_ADownedHeroBleeds_AndItsTurnEndsAtOnce()
    {
        var (battle, _) = Downed();

        var events = battle.EndTurn('g').Events;

        Assert.Contains(new BleedingChanged(Id('A'), 2, FromDamage: false), events);
        var order = events.Where(e => e is TurnStarted or TurnEnded).ToList();
        Assert.Equal(
            new IBattleEvent[] { new TurnEnded(Id('g')), new TurnStarted(Id('A')), new TurnEnded(Id('A')), new TurnStarted(Id('B')) },
            order);
        Assert.Equal(Id('B'), battle.State.ActiveUnit);
        Assert.Equal(ValidationReason.UnitDefeated, battle.Engine.Validate(new EndTurnCommand(Id('A'))).Reason);
    }

    [Fact]
    public void EachHitOnADownedHero_CostsABleeding_AndAtZeroItIsUnconscious_LyingOnItsCellWithItsItems()
    {
        // g strikes twice on its turn (down, then Bleeding 2); A bleeds to 1; B waits; g strikes again: Unconscious
        var (battle, _) = Downed(null, 19, 1, 19, 1);
        var second = battle.Use('g', TestContent.Strike, 'A').Events;
        Assert.Contains(new BleedingChanged(Id('A'), 2, FromDamage: true), second);
        battle.EndTurn('g');
        battle.EndTurn('B');

        var third = battle.Use('g', TestContent.Strike, 'A').Events;

        var hero = battle.UnitOf('A');
        Assert.Contains(new UnitUnconscious(Id('A')), third);
        Assert.True(hero.IsUnconscious);
        Assert.False(hero.IsPresent);
        Assert.Equal(hero, battle.State.UnitAt(hero.Position)); // still lies on its cell
        Assert.DoesNotContain(Id('A'), battle.State.TurnOrder);
        Assert.Equal(new[] { MinorSalve.Id }, hero.Inventory.Bag.Select(s => s.Id));
        Assert.Empty(battle.State.Drops);
        Assert.Equal( // can't be targeted any more
            ValidationReason.InvalidTarget,
            battle.Engine.Validate(new UseAbilityCommand(Id('g'), TestContent.Strike.Id, hero.Position)).Reason);
    }

    [Fact]
    public void GoingDowned_ClearsEveryCondition_AndHeatAndKinetic()
    {
        // g bolts A (Scorched); A gains 3 Heat on its turn; g bolts it down on its next turn
        var stoke = TestContent.Stoke(3);
        var battle = Started(["g..AB"], new FixedDiceRoller(20, 10, 5, 15, 1, 15, 6),
            ('g', TestContent.Arcwright(), E), ('A', TestContent.Dummy(hp: 7) with { Spells = [stoke] }, P),
            ('B', TestContent.Dummy(), P));
        battle.Use('g', TestContent.LabBolt, 'A');
        var hero = battle.UnitOf('A');
        Assert.True(hero.HasCondition("scorched"));
        battle.EndTurn('g');
        battle.Use('A', stoke, 'A');
        Assert.Equal(3, hero.Heat.Value);
        battle.EndTurn('A');
        battle.EndTurn('B');

        battle.Use('g', TestContent.LabBolt, 'A');

        Assert.True(hero.IsDowned);
        Assert.Equal(0, hero.Heat.Value);
        Assert.Equal(0, hero.Kinetic.Value);
        Assert.Empty(hero.Conditions);
    }

    [Fact]
    public void ARousingDraught_GetsAnUnconsciousHeroUpWith1Hp_OnlyOutsideCombat()
    {
        // initiative A 10, B 8, g 15: g downs A and hits it again; A bleeds to 1; g knocks it out; B strikes g down
        var parsed = TestMap.Parse(["B.......................", "Ag.....................f"]);
        var placements = new[]
        {
            new UnitPlacement(Id('A'), Frail, P, parsed.At('A'), Facing.East),
            new UnitPlacement(
                Id('B'), TestContent.Dummy(abilities: TestContent.Strike) with { Items = [new ItemStack(Draught)] }, P,
                parsed.At('B'), Facing.East),
            new UnitPlacement(Id('g'), TestContent.Dummy(hp: 3, abilities: CheapStrike), E, parsed.At('g'), Facing.West),
            new UnitPlacement(Id('f'), TestContent.Dummy(), E, parsed.At('f'), Facing.East),
        };
        var engine = new BattleEngine(
            new BattleSetup(parsed.Map, placements, Mode: BattleMode.Exploration),
            new FixedDiceRoller(10, 8, 15, 19, 1, 19, 1, 19, 1, 19, 1),
            AlwaysReact);
        engine.Start();
        var strikeA = new UseAbilityCommand(Id('g'), TestContent.Strike.Id, parsed.At('A'));
        engine.Execute(strikeA);
        engine.Execute(strikeA);
        engine.Execute(new EndTurnCommand(Id('g')));
        var draught = new UseItemCommand(Id('B'), Draught.Id, Id('A'));
        engine.Execute(new EndTurnCommand(Id('B')));
        Assert.True(engine.Execute(strikeA).IsAccepted);
        var hero = engine.State.GetUnit(Id('A'));
        Assert.True(hero.IsUnconscious);
        engine.Execute(new EndTurnCommand(Id('g')));
        Assert.Equal(ValidationReason.InCombat, engine.Validate(draught).Reason);

        var won = engine.Execute(new UseAbilityCommand(Id('B'), TestContent.Strike.Id, parsed.At('g'))).Events;
        Assert.DoesNotContain(won, e => e is UnitGotUp); // the Unconscious stay down after a win
        Assert.Equal(BattlePhase.Exploring, engine.State.Phase);
        Assert.Equal(
            ValidationReason.InvalidTarget, engine.Validate(new UseItemCommand(Id('B'), Draught.Id)).Reason);

        var events = engine.Execute(draught).Events;

        Assert.Contains(new UnitGotUp(Id('A'), parsed.At('A'), 1), events);
        Assert.True(hero.IsAlive);
        Assert.False(hero.IsUnconscious);
        Assert.Equal(1, hero.Hp);
        Assert.DoesNotContain(engine.State.GetUnit(Id('B')).Inventory.Bag, s => s.Id == Draught.Id);
    }

    [Fact]
    public void Stabilize_StopsTheBleeding_AndTheHeroStaysDown()
    {
        var (battle, _) = Downed();
        battle.EndTurn('g'); // A bleeds to 2

        var events = battle.Use('B', Stabilize, 'A').Events;

        Assert.Contains(new UnitStabilized(Id('B'), Id('A')), events);
        Assert.Equal(2, battle.UnitOf('B').Resources.Tokens);
        Assert.Equal(
            ValidationReason.AlreadyStabilized,
            battle.Engine.Validate(new UseAbilityCommand(Id('B'), Stabilize.Id, new GridPos(1, 0))).Reason);
        battle.EndTurn('B');
        battle.EndTurn('g');
        Assert.Equal(2, battle.UnitOf('A').Bleeding); // no countdown at its turn start
        Assert.True(battle.UnitOf('A').IsDowned);
    }

    [Fact]
    public void AidAbilities_NeedAnAdjacentDownedAlly()
    {
        var battle = Started(["gA.B"], new FixedDiceRoller(20, 10, 5, 19, 1),
            ('g', Striker, E), ('A', Frail, P), ('B', TestContent.Dummy(), P));
        battle.Use('g', TestContent.Strike, 'A');
        battle.EndTurn('g');

        Assert.Equal(
            ValidationReason.OutOfRange,
            battle.Engine.Validate(new UseAbilityCommand(Id('B'), Stabilize.Id, new GridPos(1, 0))).Reason);
        Assert.Equal(
            ValidationReason.InvalidTarget,
            battle.Engine.Validate(new UseAbilityCommand(Id('B'), Stabilize.Id, new GridPos(2, 0))).Reason);
        Assert.DoesNotContain(battle.UnitOf('g').Abilities, a => a.IsAid); // heroes only

        var (beside, _) = Downed(); // B beside A, with no salve
        beside.EndTurn('g');
        Assert.Equal(
            ValidationReason.NoSalve,
            beside.Engine.Validate(new UseAbilityCommand(Id('B'), Administer.Id, new GridPos(1, 0))).Reason);
    }

    [Fact]
    public void Administer_UsesTheHelpersBiggestSalve_AndTheAllyGetsUp()
    {
        var helper = TestContent.Dummy() with { Items = [new ItemStack(MinorSalve), new ItemStack(StandardSalve)] };
        var (battle, _) = Downed(helper, 1, 1); // Standard Salve: 2d4 → 1 + 1
        battle.EndTurn('g');

        var events = battle.Use('B', Administer, 'A').Events;

        Assert.Contains(new ItemUsed(Id('B'), StandardSalve.Id, 0), events);
        Assert.Contains(new UnitHealed(Id('A'), 2, 2), events);
        Assert.Contains(new UnitGotUp(Id('A'), new GridPos(1, 0), 2), events);
        var hero = battle.UnitOf('A');
        Assert.True(hero.IsAlive);
        Assert.False(hero.IsDowned);
        Assert.Equal(0, hero.Bleeding);
        Assert.Equal(1, battle.UnitOf('B').Resources.Tokens);
        Assert.Equal(new[] { MinorSalve.Id }, battle.UnitOf('B').Inventory.Bag.Select(s => s.Id));
    }

    [Fact]
    public void WhenNoHeroStands_TheEnemiesWin()
    {
        var battle = Started(["gA"], new FixedDiceRoller(20, 10, 19, 1), ('g', Striker, E), ('A', Frail, P));

        var events = battle.Use('g', TestContent.Strike, 'A').Events;

        Assert.Contains(new UnitDowned(Id('A'), 3), events);
        Assert.Contains(new BattleEnded(E), events);
    }

    [Fact]
    public void Enemies_StrikeAStandingHero_BeforeADownedOne_AndTheDownedOneOnlyWhenNoOneElseIsInReach()
    {
        var (battle, _) = Downed();
        var context = new AiContext(battle.Engine);

        var choice = new MeleeBrain().ChooseNext(context);
        Assert.Equal(new UseAbilityCommand(Id('g'), TestContent.Strike.Id, new GridPos(1, 0)), choice); // only A in reach

        var beside = Started(["Bg", ".A"], new FixedDiceRoller(20, 10, 5, 19, 1),
            ('g', Striker, E), ('A', Frail, P), ('B', TestContent.Dummy(), P));
        beside.Use('g', TestContent.Strike, 'A');
        Assert.Equal(
            new UseAbilityCommand(Id('g'), TestContent.Strike.Id, new GridPos(0, 0)),
            new MeleeBrain().ChooseNext(new AiContext(beside.Engine)));
    }

    [Fact]
    public void AnAiHero_HelpsADownedAllyFirst()
    {
        var (battle, _) = Downed();
        battle.EndTurn('g');

        var choice = new AidBrain(new MeleeBrain()).ChooseNext(new AiContext(battle.Engine));

        Assert.Equal(new UseAbilityCommand(Id('B'), Stabilize.Id, new GridPos(1, 0)), choice); // no salve: Stabilize
    }

    [Fact]
    public void AfterAVictory_DownedHeroesGetUpWith1Hp_ThenFieldRest()
    {
        // initiative A 10, B 8, g 15: g downs A; A bleeds; B strikes g down (3 HP): the combat is won (f is far away)
        var parsed = TestMap.Parse(["B.......................", "Ag.....................f"]);
        var placements = new[]
        {
            new UnitPlacement(Id('A'), Frail, P, parsed.At('A'), Facing.East),
            new UnitPlacement(Id('B'), TestContent.Dummy(abilities: TestContent.Strike), P, parsed.At('B'), Facing.East),
            new UnitPlacement(Id('g'), TestContent.Dummy(hp: 3, abilities: CheapStrike), E, parsed.At('g'), Facing.West),
            new UnitPlacement(Id('f'), TestContent.Dummy(), E, parsed.At('f'), Facing.East), // far: the map isn't cleared
        };
        var engine = new BattleEngine(
            new BattleSetup(parsed.Map, placements, Mode: BattleMode.Exploration),
            new FixedDiceRoller(10, 8, 15, 19, 1, 19, 1),
            AlwaysReact);
        engine.Start();
        Assert.True(engine.Execute(new UseAbilityCommand(Id('g'), TestContent.Strike.Id, parsed.At('A'))).IsAccepted);
        engine.Execute(new EndTurnCommand(Id('g')));

        var events = engine.Execute(new UseAbilityCommand(Id('B'), TestContent.Strike.Id, parsed.At('g'))).Events.ToList();

        var up = events.FindIndex(e => e is UnitGotUp);
        Assert.Equal(new UnitGotUp(Id('A'), parsed.At('A'), 1), events[up]);
        Assert.True(up > events.FindIndex(e => e is CombatEnded));
        Assert.True(up < events.FindIndex(e => e is FieldRest));
        var hero = engine.State.GetUnit(Id('A'));
        Assert.Equal(2, hero.Hp); // 1, then Field Rest ceil(3 × 25%)
        Assert.False(hero.IsDowned);
        Assert.Equal(BattlePhase.Exploring, engine.State.Phase);
    }
}
