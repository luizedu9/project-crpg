using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Debug cheats (PROJECT_SPEC §4.12): validated like any command, their changes told by the usual events.</summary>
public sealed class CheatTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    /// <summary>A (initiative 20, acting first) and B (5) are heroes with 4 base Mana; g (10) is the only enemy.</summary>
    private static TestBattle NewBattle()
    {
        var hero = TestContent.Dummy() with { MaxMana = 4 };
        return Started(["A.g.B", "....."], new FixedDiceRoller([20, 10, 5]),
            ('A', hero, P), ('g', TestContent.Dummy(), E), ('B', hero, P));
    }

    private static CommandResult Cheat(TestBattle battle, char marker, CheatKind kind, int? amount = null) =>
        battle.Engine.Execute(new CheatCommand(Id(marker), kind, amount));

    [Fact]
    public void Damage_ThenHeal_WithoutAmount_GoesBackToFull_AndTellsTheCheatFirst()
    {
        var battle = NewBattle();

        Assert.True(Cheat(battle, 'B', CheatKind.Damage, 6).IsAccepted);
        var healed = Cheat(battle, 'B', CheatKind.Heal);

        Assert.True(healed.IsAccepted);
        Assert.IsType<CheatUsed>(healed.Events[0]);
        Assert.Contains(new UnitHealed(Id('B'), 6, 10), healed.Events);
        Assert.Equal(ValidationReason.NoEffect, battle.Engine.Validate(new CheatCommand(Id('B'), CheatKind.Heal)).Reason);
    }

    [Fact]
    public void Level_MovesTheWholeParty_UpWithEachLevelsGrowth_AndBackDown()
    {
        var battle = NewBattle();
        var a = battle.UnitOf('A');
        var b = battle.UnitOf('B');

        var up = Cheat(battle, 'B', CheatKind.Level, 3); // asked on B, off A's turn: A rises too

        Assert.True(up.IsAccepted);
        Assert.Equal([2, 3, 2, 3], up.Events.OfType<LevelReached>().Select(e => e.Level));
        Assert.Equal((3, 900, 16, 16, 6), (a.Level, a.Xp, a.MaxHp, a.Hp, a.Mana.Max));
        Assert.Equal((3, 900, 16, 16, 6), (b.Level, b.Xp, b.MaxHp, b.Hp, b.Mana.Max));
        Assert.Equal(1, battle.UnitOf('g').Level);
        Assert.Equal(ValidationReason.NoEffect, battle.Engine.Validate(new CheatCommand(Id('A'), CheatKind.Level, 3)).Reason);

        Assert.True(Cheat(battle, 'g', CheatKind.Level, 1).IsAccepted); // any unit can ask
        Assert.Equal((1, 0, 10, 10, 4), (a.Level, a.Xp, a.MaxHp, a.Hp, a.Mana.Max));
        Assert.Equal((1, 0, 10, 10, 4), (b.Level, b.Xp, b.MaxHp, b.Hp, b.Mana.Max));
        Assert.Equal(ValidationReason.InvalidAmount, battle.Engine.Validate(new CheatCommand(Id('B'), CheatKind.Level, 13)).Reason);
    }

    [Fact]
    public void Xp_GoesToEveryHero()
    {
        var battle = NewBattle();

        Assert.True(Cheat(battle, 'A', CheatKind.Xp, 300).IsAccepted);

        Assert.Equal((300, 2), (battle.UnitOf('A').Xp, battle.UnitOf('A').Level));
        Assert.Equal((300, 2), (battle.UnitOf('B').Xp, battle.UnitOf('B').Level));
    }

    [Fact]
    public void Kill_DownsAHero_ThenKnocksItOut_AndHealGetsItUp()
    {
        var battle = NewBattle();
        var hero = battle.UnitOf('B');

        Assert.Contains(Cheat(battle, 'B', CheatKind.Kill).Events, e => e is UnitDowned);
        Assert.Contains(Cheat(battle, 'B', CheatKind.Kill).Events, e => e is UnitUnconscious);
        var up = Cheat(battle, 'B', CheatKind.Heal);

        Assert.Contains(up.Events, e => e is UnitGotUp);
        Assert.True(hero.IsAlive && !hero.IsUnconscious && hero.Hp == hero.MaxHp);
    }

    [Fact]
    public void KillEnemies_DefeatsTheLastEnemy_AndEndsTheBattle()
    {
        var battle = NewBattle();

        var result = Cheat(battle, 'A', CheatKind.KillEnemies);

        Assert.Contains(new UnitDefeated(Id('g')), result.Events);
        Assert.Equal((BattlePhase.Ended, Faction.Player), (battle.State.Phase, battle.State.Winner));
    }

    [Fact]
    public void Remove_TakesTheActingHeroOutOfPlay_EndsItsTurn_AndTheBattleGoesOn()
    {
        var battle = NewBattle();
        var hero = battle.UnitOf('A');

        var result = Cheat(battle, 'A', CheatKind.Remove);

        Assert.Contains(new UnitDefeated(Id('A')), result.Events);
        Assert.DoesNotContain(result.Events, e => e is UnitDowned or ItemsDropped or ExperienceGained);
        Assert.False(hero.IsOnBoard);
        Assert.Null(battle.State.UnitAt(hero.Position));
        Assert.DoesNotContain(Id('A'), battle.State.TurnOrder);
        Assert.Equal(Id('g'), battle.State.ActiveUnit);
        Assert.Equal(BattlePhase.InProgress, battle.State.Phase);
        Assert.Equal(ValidationReason.UnitDefeated,
            battle.Engine.Validate(new CheatCommand(Id('A'), CheatKind.Remove)).Reason);
    }

    [Fact]
    public void Pools_SetOrFill_OnlyThePoolsTheUnitHas()
    {
        var battle = NewBattle();
        var hero = battle.UnitOf('A');

        Assert.True(battle.Engine.Execute(new CheatCommand(Id('A'), CheatKind.Pool, 0, PoolKind.Mana)).IsAccepted);
        Assert.Equal(0, hero.Mana.Value);
        Assert.Contains(new ResourceChanged(Id('A'), PoolKind.Mana, 0, 4, ResourceChangeCause.Cheat),
            Cheat(battle, 'A', CheatKind.FillPools).Events);
        Assert.Equal(ValidationReason.InvalidTarget,
            battle.Engine.Validate(new CheatCommand(Id('A'), CheatKind.Pool, Pool: PoolKind.Kinetic)).Reason);
    }

    [Fact]
    public void Tokens_OnlyForTheActingUnit()
    {
        var battle = NewBattle();

        Assert.True(Cheat(battle, 'A', CheatKind.Tokens, 0).IsAccepted);
        Assert.Equal(0, battle.UnitOf('A').Resources.Tokens);
        Assert.True(Cheat(battle, 'A', CheatKind.Tokens).IsAccepted);
        Assert.Equal(battle.State.Rules.TokensPerTurn, battle.UnitOf('A').Resources.Tokens);
        Assert.Equal(ValidationReason.NotYourTurn, battle.Engine.Validate(new CheatCommand(Id('B'), CheatKind.Tokens)).Reason);
    }

    [Fact]
    public void Teleport_ToAFreeCell_NotOntoAUnit()
    {
        var battle = NewBattle();

        Assert.Equal(ValidationReason.Occupied,
            battle.Engine.Validate(new CheatCommand(Id('A'), CheatKind.Teleport, Cell: new GridPos(2, 0))).Reason);
        var result = battle.Engine.Execute(new CheatCommand(Id('A'), CheatKind.Teleport, Cell: new GridPos(3, 1)));

        Assert.Contains(new UnitTeleported(Id('A'), new GridPos(0, 0), new GridPos(3, 1)), result.Events);
        Assert.Equal(new GridPos(3, 1), battle.UnitOf('A').Position);
    }

    [Fact]
    public void GoldAndItems_GoToTheUnit_GoldNeverBelowZero()
    {
        var battle = NewBattle();
        var hero = battle.UnitOf('A');

        Assert.True(Cheat(battle, 'A', CheatKind.Gold, 100).IsAccepted);
        Assert.Equal(100, hero.Inventory.Gold);
        Assert.True(Cheat(battle, 'A', CheatKind.Gold, -1000).IsAccepted);
        Assert.Equal(0, hero.Inventory.Gold);
        Assert.True(battle.Engine.Execute(
            new CheatCommand(Id('A'), CheatKind.Item, Item: new ItemStack(TestContent.Longsword, 2))).IsAccepted);
        Assert.Equal(2, hero.Inventory.CountInBag("longsword"));
    }

    [Fact]
    public void Condition_ThenCleanse_RemovesIt()
    {
        var battle = NewBattle();

        Assert.True(battle.Engine.Execute(new CheatCommand(Id('B'), CheatKind.Condition, ConditionId: "wet")).IsAccepted);
        Assert.Contains(battle.UnitOf('B').Conditions, c => c.Definition.Id == "wet");
        Assert.Contains(Cheat(battle, 'B', CheatKind.Cleanse).Events, e => e is ConditionRemoved { ConditionId: "wet" });
        Assert.Empty(battle.UnitOf('B').Conditions);
        Assert.Equal(ValidationReason.InvalidTarget,
            battle.Engine.Validate(new CheatCommand(Id('B'), CheatKind.Condition, ConditionId: "nope")).Reason);
    }

    [Fact]
    public void God_Capacitor_StillRemovesTheChargesItDraws()
    {
        var battle = Started(["Ac...."], new FixedDiceRoller(20, 1, 15),
            ('A', TestContent.Electrician(TestContent.ChargeField(9), TestContent.Capacitor), P), ('c', TestContent.Dummy(hp: 60), E));
        Assert.True(Cheat(battle, 'A', CheatKind.God).IsAccepted);
        battle.Use('A', TestContent.ChargeField(9), 'A');

        Assert.True(battle.Use('A', TestContent.Capacitor, 'A').IsAccepted);

        Assert.False(battle.UnitOf('A').HasCondition("charged"));
        Assert.False(battle.UnitOf('c').HasCondition("charged"));
        Assert.Equal(2, battle.UnitOf('A').Conditions.Single(c => c.Definition.Id == "capacitor").Stacks);
    }

    [Fact]
    public void God_SpendsNoTokensOrPools_CastsASpellAgain_AndTogglesOff()
    {
        var battle = Started(["A...c...."], new FixedDiceRoller([20, 1, .. Enumerable.Repeat(1, 40)]), new Crpg.Core.Abilities.RulesConfig(),
            ('A', TestContent.Thermalist(TestContent.FireBolt), P), ('c', TestContent.Dummy(hp: 60), E));
        var a = battle.UnitOf('A');

        Assert.True(Cheat(battle, 'A', CheatKind.God).IsAccepted);
        Assert.True(a.GodMode);
        var (tokens, mana, heat) = (a.Resources.Tokens, a.Mana.Value, a.Heat.Value);
        Assert.Equal(a.Heat.Max, heat); // turning it on fills the pools

        for (var i = 0; i < 3; i++)
        {
            Assert.True(battle.Use('A', TestContent.FireBolt, 'c').IsAccepted); // 2 tokens, 1 Heat + 1 Mana, once a turn
        }

        Assert.True(battle.Move('A', new GridPos(1, 0)).IsAccepted);
        Assert.Equal((tokens, mana, heat), (a.Resources.Tokens, a.Mana.Value, a.Heat.Value));

        Assert.True(Cheat(battle, 'A', CheatKind.God).IsAccepted);
        Assert.False(a.GodMode);
        Assert.Equal(ValidationReason.SpellAlreadyCast, battle.Use('A', TestContent.FireBolt, 'c').Reason);
    }
}
