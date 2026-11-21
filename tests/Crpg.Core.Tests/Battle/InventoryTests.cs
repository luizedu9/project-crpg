using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Equipping weapons and consumable (thrown) weapons (spec §3.12).</summary>
public sealed class InventoryTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly AbilityId Slash = new("slash");
    private static readonly AbilityId Pierce = new("pierce");
    private static readonly AbilityId Throw = new("throw");

    private static TestBattle FighterVsDummy(string[] rows, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]),
            ('F', TestContent.Fighter, P), ('c', TestContent.Dummy(hp: 30), E));

    private static CommandResult Equip(TestBattle battle, string weapon) =>
        battle.Engine.Execute(new EquipWeaponCommand(Id('F'), weapon));

    private static CommandResult Use(TestBattle battle, AbilityId ability, GridPos target) =>
        battle.Engine.Execute(new UseAbilityCommand(Id('F'), ability, target));

    [Fact]
    public void Equip_SwapsTheUsableAbilities_AndEmitsEvent()
    {
        var battle = FighterVsDummy(["F...c"]);

        var result = Equip(battle, "lance");

        Assert.Equal(new WeaponEquipped(Id('F'), "lance"), Assert.Single(result.Events));
        Assert.Equal("lance", battle.UnitOf('F').EquippedWeapon?.Id);
        Assert.Equal(new[] { Pierce, Throw }, battle.UnitOf('F').Abilities.Select(a => a.Id));
        Assert.Equal(ValidationReason.UnknownAbility, Use(battle, Slash, new GridPos(4, 0)).Reason);
    }

    [Fact]
    public void Equip_IsFreeByDefault()
    {
        var battle = FighterVsDummy(["F...c"]);

        Equip(battle, "lance");
        Equip(battle, "longsword");

        Assert.Equal(new TurnResources(6, 1, 0), battle.UnitOf('F').Resources);
    }

    [Fact]
    public void Equip_CostComesFromRulesConfig()
    {
        var parsed = TestMap.Parse("F...c");
        var rules = RulesConfig.Default with { EquipActionCost = 1, EquipMoveCost = 2 };
        var setup = new BattleSetup(parsed.Map,
        [
            new UnitPlacement(Id('F'), TestContent.Fighter, P, parsed.At('F')),
            new UnitPlacement(Id('c'), TestContent.Dummy(), E, parsed.At('c')),
        ], rules);
        var engine = new BattleEngine(setup, new FixedDiceRoller(20, 1));
        engine.Start();

        engine.Execute(new EquipWeaponCommand(Id('F'), "lance"));
        var second = engine.Execute(new EquipWeaponCommand(Id('F'), "longsword"));

        Assert.Equal(new TurnResources(4, 0, 0), engine.State.GetUnit(Id('F')).Resources);
        Assert.Equal(ValidationReason.NoActionLeft, second.Reason);
    }

    [Theory]
    [InlineData("longsword", ValidationReason.AlreadyEquipped)]
    [InlineData("shortbow", ValidationReason.WeaponNotCarried)]
    public void Equip_Invalid_IsRejected(string weapon, ValidationReason expected)
    {
        Assert.Equal(expected, Equip(FighterVsDummy(["F...c"]), weapon).Reason);
    }

    [Fact]
    public void Equip_OnAnotherUnitsTurn_IsRejected()
    {
        var battle = FighterVsDummy(["F...c"]);

        Assert.Equal(ValidationReason.NotYourTurn, battle.Engine.Execute(new EquipWeaponCommand(Id('c'), "x")).Reason);
    }

    [Fact]
    public void Throw_RemovesTheLance_HitOrMiss_AndLeavesTheUnitUnarmed()
    {
        var battle = FighterVsDummy(["F...c"], 2);
        Equip(battle, "lance");

        var result = Use(battle, Throw, new GridPos(4, 0));

        Assert.IsType<AbilityUsed>(result.Events[0]);
        Assert.Equal(new WeaponLost(Id('F'), "lance"), result.Events[1]);
        Assert.False(Assert.IsType<AttackRolled>(result.Events[2]).Hit);
        var fighter = battle.UnitOf('F');
        Assert.Null(fighter.EquippedWeapon);
        Assert.Equal(new[] { "longsword" }, fighter.Inventory.Select(w => w.Id));
        Assert.Empty(fighter.Abilities);
    }

    [Fact]
    public void AfterThrowing_TheUnitCanEquipAnotherWeapon()
    {
        var battle = FighterVsDummy(["F...c"], 15, 3);
        Equip(battle, "lance");
        Use(battle, Throw, new GridPos(4, 0));

        Assert.True(Equip(battle, "longsword").IsAccepted);
        Assert.Equal(ValidationReason.WeaponNotCarried, Equip(battle, "lance").Reason);
    }

    [Fact]
    public void RejectedThrow_KeepsTheLance()
    {
        var battle = FighterVsDummy(["F........c"]);
        Equip(battle, "lance");

        Assert.Equal(ValidationReason.OutOfRange, Use(battle, Throw, new GridPos(9, 0)).Reason);
        Assert.Equal("lance", battle.UnitOf('F').EquippedWeapon?.Id);
    }

    [Fact]
    public void Pierce_DoesNotConsumeTheLance()
    {
        var battle = FighterVsDummy(["Fc"], 15, 3);
        Equip(battle, "lance");

        Assert.True(Use(battle, Pierce, new GridPos(1, 0)).IsAccepted);
        Assert.Equal("lance", battle.UnitOf('F').EquippedWeapon?.Id);
    }

    [Fact]
    public void Setup_StartingWeaponNotCarried_Throws()
    {
        var parsed = TestMap.Parse("F.c");
        var bad = TestContent.Fighter with { StartingWeaponId = "axe" };

        Assert.Throws<ArgumentException>(() => new BattleEngine(new BattleSetup(parsed.Map,
        [
            new UnitPlacement(Id('F'), bad, P, parsed.At('F')),
            new UnitPlacement(Id('c'), TestContent.Dummy(), E, parsed.At('c')),
        ]), new FixedDiceRoller()));
    }

    [Fact]
    public void Setup_TwoWeaponsWithTheSameId_Throws()
    {
        var parsed = TestMap.Parse("F.c");
        var twin = TestContent.Armed(weapons: [TestContent.Longsword, TestContent.Longsword]);

        Assert.Throws<ArgumentException>(() => new BattleEngine(new BattleSetup(parsed.Map,
        [
            new UnitPlacement(Id('F'), twin, P, parsed.At('F')),
            new UnitPlacement(Id('c'), TestContent.Dummy(), E, parsed.At('c')),
        ]), new FixedDiceRoller()));
    }
}
