using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Items, equipment slots, thrown weapons and ammunition (spec §3.12).</summary>
public sealed class InventoryTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly AbilityId Slash = new("slash");
    private static readonly AbilityId Pierce = new("pierce");
    private static readonly AbilityId Throw = new("throw");
    private static readonly AbilityId Shoot = new("shoot");

    /// <summary>A one-handed weapon that can also be held in the left hand (dual wielding).</summary>
    private static readonly WeaponDefinition OffHandDagger =
        TestContent.Dagger with { Slots = [EquipmentSlot.RightHand, EquipmentSlot.LeftHand] };

    private static TestBattle FighterVsDummy(string[] rows, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]),
            ('F', TestContent.Fighter, P), ('c', TestContent.Dummy(hp: 30), E));

    private static TestBattle ArcherVsDummy(string[] rows, UnitDefinition? archer = null, int targetHp = 30, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]),
            ('F', archer ?? TestContent.Archer, P), ('c', TestContent.Dummy(hp: targetHp), E));

    private static CommandResult Equip(TestBattle battle, string item, EquipmentSlot? slot = null) =>
        battle.Engine.Execute(new EquipItemCommand(Id('F'), item, slot));

    private static CommandResult Unequip(TestBattle battle, EquipmentSlot slot) =>
        battle.Engine.Execute(new UnequipItemCommand(Id('F'), slot));

    private static CommandResult Use(TestBattle battle, AbilityId ability, GridPos target) =>
        battle.Engine.Execute(new UseAbilityCommand(Id('F'), ability, target));

    private static Inventory InventoryOf(TestBattle battle) => battle.UnitOf('F').Inventory;

    // ---- Starting inventory

    [Fact]
    public void Start_EquipsTheFirstWeaponAndAmmunition_TheRestIsInTheBag()
    {
        var inventory = InventoryOf(ArcherVsDummy(["F...c"]));

        Assert.Equal("shortbow", inventory.Weapon?.Id);
        Assert.Equal(new ItemStack(TestContent.Arrow, 20), inventory.Ammunition);
        Assert.Equal(new[] { "dagger", "fire_arrow" }, inventory.Bag.Select(s => s.Id));
        Assert.True(inventory.IsLeftHandBlocked);
    }

    // ---- Equipping (tests 1–4)

    [Fact]
    public void Equip_SwapsTheUsableAbilities_AndReturnsTheOldWeaponToTheBag()
    {
        var battle = FighterVsDummy(["F...c"]);

        var result = Equip(battle, "lance");

        Assert.Equal(
            new IBattleEvent[]
            {
                new ItemUnequipped(Id('F'), "longsword", EquipmentSlot.RightHand),
                new ItemEquipped(Id('F'), "lance", EquipmentSlot.RightHand),
            },
            result.Events);
        Assert.Equal("lance", battle.UnitOf('F').EquippedWeapon?.Id);
        Assert.Equal(new[] { "longsword" }, InventoryOf(battle).Bag.Select(s => s.Id));
        Assert.Equal(new[] { Pierce, Throw }, battle.UnitOf('F').Abilities.Select(a => a.Id));
        Assert.Equal(ValidationReason.UnknownAbility, Use(battle, Slash, new GridPos(4, 0)).Reason);
    }

    [Fact]
    public void Equip_IntoASlotTheItemDoesNotList_IsRejected()
    {
        var battle = FighterVsDummy(["F...c"]);

        Assert.Equal(ValidationReason.WrongSlot, Equip(battle, "lance", EquipmentSlot.LeftHand).Reason);
        Assert.Equal(ValidationReason.WrongSlot, Equip(battle, "lance", EquipmentSlot.Head).Reason);
    }

    [Fact]
    public void Equip_WithoutASlot_UsesTheFirstFreeSlotOfTheList()
    {
        var fighter = TestContent.Fighter with { Items = UnitDefinition.Carry(TestContent.Longsword, OffHandDagger) };
        var battle = Started(["F...c"], new FixedDiceRoller(20, 1), ('F', fighter, P), ('c', TestContent.Dummy(), E));

        var result = Equip(battle, "dagger");

        Assert.Equal(new ItemEquipped(Id('F'), "dagger", EquipmentSlot.LeftHand), Assert.Single(result.Events));
        Assert.Equal("longsword", InventoryOf(battle).Weapon?.Id);
        Assert.Equal(new[] { Slash }, battle.UnitOf('F').Abilities.Select(a => a.Id)); // the left hand grants nothing yet
    }

    [Fact]
    public void TwoHanded_EmptiesTheLeftHand_AndBlocksIt()
    {
        var fighter = TestContent.Fighter with
        {
            Items = UnitDefinition.Carry(TestContent.Longsword, OffHandDagger, TestContent.Lance),
            Equipment = new Dictionary<EquipmentSlot, string>
            {
                [EquipmentSlot.RightHand] = "longsword",
                [EquipmentSlot.LeftHand] = "dagger",
            },
        };
        var battle = Started(["F...c"], new FixedDiceRoller(20, 1), ('F', fighter, P), ('c', TestContent.Dummy(), E));

        var result = Equip(battle, "lance");

        Assert.Equal(
            new IBattleEvent[]
            {
                new ItemUnequipped(Id('F'), "longsword", EquipmentSlot.RightHand),
                new ItemUnequipped(Id('F'), "dagger", EquipmentSlot.LeftHand),
                new ItemEquipped(Id('F'), "lance", EquipmentSlot.RightHand),
            },
            result.Events);
        Assert.Null(InventoryOf(battle).InSlot(EquipmentSlot.LeftHand));
        Assert.Equal(ValidationReason.HandBlocked, Equip(battle, "dagger", EquipmentSlot.LeftHand).Reason);
    }

    [Fact]
    public void Unequip_ReturnsTheItemToTheBag_AndTheRightHandLeavesTheUnitUnarmed()
    {
        var battle = FighterVsDummy(["F...c"]);

        var result = Unequip(battle, EquipmentSlot.RightHand);

        Assert.Equal(new ItemUnequipped(Id('F'), "longsword", EquipmentSlot.RightHand), Assert.Single(result.Events));
        Assert.Null(battle.UnitOf('F').EquippedWeapon);
        Assert.Empty(battle.UnitOf('F').Abilities);
        Assert.Equal(new[] { "lance", "longsword" }, InventoryOf(battle).Bag.Select(s => s.Id));
        Assert.Equal(ValidationReason.SlotEmpty, Unequip(battle, EquipmentSlot.RightHand).Reason);
    }

    [Fact]
    public void Equip_CostsTheBonusAction_ByDefault()
    {
        var battle = FighterVsDummy(["F...c"]);

        Assert.True(Equip(battle, "lance").IsAccepted); // a swap is one equip

        Assert.Equal(new TurnResources(6, 1, 0, 0), battle.UnitOf('F').Resources);
        Assert.Equal(ValidationReason.NoBonusActionLeft, Unequip(battle, EquipmentSlot.RightHand).Reason);
        Assert.Equal(ValidationReason.NoBonusActionLeft, Equip(battle, "longsword").Reason);
    }

    [Fact]
    public void Equip_CostComesFromRulesConfig()
    {
        var parsed = TestMap.Parse("F...c");
        var rules = RulesConfig.Default with { EquipActionCost = 1, EquipMoveCost = 2, EquipBonusActionCost = 0 };
        var setup = new BattleSetup(parsed.Map,
        [
            new UnitPlacement(Id('F'), TestContent.Fighter, P, parsed.At('F')),
            new UnitPlacement(Id('c'), TestContent.Dummy(), E, parsed.At('c')),
        ], rules);
        var engine = new BattleEngine(setup, new FixedDiceRoller(20, 1));
        engine.Start();

        engine.Execute(new EquipItemCommand(Id('F'), "lance"));
        var second = engine.Execute(new EquipItemCommand(Id('F'), "longsword"));

        Assert.Equal(new TurnResources(4, 0, 0, 1), engine.State.GetUnit(Id('F')).Resources);
        Assert.Equal(ValidationReason.NoActionLeft, second.Reason);
    }

    [Theory]
    [InlineData("longsword", ValidationReason.AlreadyEquipped)]
    [InlineData("shortbow", ValidationReason.ItemNotCarried)]
    public void Equip_Invalid_IsRejected(string item, ValidationReason expected)
    {
        Assert.Equal(expected, Equip(FighterVsDummy(["F...c"]), item).Reason);
    }

    [Fact]
    public void Equip_OnAnotherUnitsTurn_IsRejected()
    {
        var battle = FighterVsDummy(["F...c"]);

        Assert.Equal(ValidationReason.NotYourTurn, battle.Engine.Execute(new EquipItemCommand(Id('c'), "x")).Reason);
    }

    // ---- Thrown weapons (test 9)

    [Fact]
    public void Throw_RemovesTheLance_HitOrMiss_AndLeavesTheUnitUnarmed()
    {
        var battle = FighterVsDummy(["F...c"], 2);
        Equip(battle, "lance");

        var result = Use(battle, Throw, new GridPos(4, 0));

        Assert.IsType<AbilityUsed>(result.Events[0]);
        Assert.Equal(new ItemConsumed(Id('F'), "lance", EquipmentSlot.RightHand, 0), result.Events[1]);
        Assert.False(Assert.IsType<AttackRolled>(result.Events[3]).Hit);
        var fighter = battle.UnitOf('F');
        Assert.Null(fighter.EquippedWeapon);
        Assert.Equal(new[] { "longsword" }, fighter.Inventory.Bag.Select(s => s.Id));
        Assert.Empty(fighter.Abilities);
    }

    [Fact]
    public void AfterThrowing_TheUnitCanEquipAnotherWeapon()
    {
        var battle = FighterVsDummy(["F...c"], 15, 3);
        Equip(battle, "lance");
        Use(battle, Throw, new GridPos(4, 0));
        battle.EndTurn('F');
        battle.EndTurn('c');

        Assert.True(Equip(battle, "longsword").IsAccepted);
        Assert.Equal(ValidationReason.ItemNotCarried, Equip(battle, "lance").Reason);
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

    // ---- Ammunition (tests 5–8)

    [Fact]
    public void Shoot_WithoutAmmunition_IsRejected_AndRollsNothing()
    {
        var archer = TestContent.Archer with
        {
            Equipment = TestContent.InHand("shortbow"),
        };
        var dice = new FixedDiceRoller(20, 1, 15, 3);
        var battle = Started(["F...c"], dice, ('F', archer, P), ('c', TestContent.Dummy(hp: 30), E));

        Assert.Equal(ValidationReason.NoAmmunition, Use(battle, Shoot, new GridPos(4, 0)).Reason);
        Assert.Equal(2, dice.Remaining);
        Assert.Empty(battle.Engine.GetTargetingArea(Id('F'), Shoot).ValidTargets);
    }

    [Fact]
    public void Shoot_SpendsOneArrow_HitOrMiss()
    {
        var battle = ArcherVsDummy(["F...c"], rolls: [2]);

        var result = Use(battle, Shoot, new GridPos(4, 0));

        Assert.Equal(new ItemConsumed(Id('F'), "arrow", EquipmentSlot.Ammunition, 19), result.Events[1]);
        Assert.False(Assert.IsType<AttackRolled>(result.Events[3]).Hit);
        Assert.Equal(19, battle.UnitOf('F').EquippedAmmunition?.Quantity);
    }

    [Fact]
    public void LastArrow_EmptiesTheSlot_AndArrowsInTheBagAreNotLoaded()
    {
        var archer = TestContent.Archer with
        {
            Items = [new(TestContent.Shortbow), new(TestContent.Arrow, 1), new(TestContent.FireArrow, 10)],
        };
        var battle = ArcherVsDummy(["F...c"], archer, rolls: [2]);

        Use(battle, Shoot, new GridPos(4, 0));
        battle.EndTurn('F');
        battle.EndTurn('c');

        Assert.Null(battle.UnitOf('F').EquippedAmmunition);
        Assert.Equal(new ItemStack(TestContent.FireArrow, 10), Assert.Single(InventoryOf(battle).Bag));
        Assert.Equal(ValidationReason.NoAmmunition, Use(battle, Shoot, new GridPos(4, 0)).Reason);
    }

    [Fact]
    public void EquippingAmmunition_SwapsTheStacks()
    {
        var battle = ArcherVsDummy(["F...c"]);

        var result = Equip(battle, "fire_arrow");

        Assert.Equal(new ItemEquipped(Id('F'), "fire_arrow", EquipmentSlot.Ammunition), result.Events[^1]);
        Assert.Equal(new ItemStack(TestContent.FireArrow, 10), battle.UnitOf('F').EquippedAmmunition);
        Assert.Contains(new ItemStack(TestContent.Arrow, 20), InventoryOf(battle).Bag);
    }

    [Fact]
    public void FireArrow_OnHit_DealsNormalDamage_ThenHeatsTheTarget()
    {
        // d20 15 hits; 1d6 = 3 + Might 2 = 5.
        var battle = ArcherVsDummy(["F...c"], rolls: [15, 3]);
        Equip(battle, "fire_arrow");

        var result = Use(battle, Shoot, new GridPos(4, 0));

        Assert.Equal(5, Assert.Single(result.Events.OfType<DamageDealt>()).Amount);
        var heat = Assert.Single(result.Events.OfType<ResourceChanged>(), e => e.Unit == Id('c'));
        Assert.Equal((PoolKind.Thermal, 3), (heat.Pool, heat.Delta));
        Assert.Equal(3, battle.UnitOf('c').Thermal.Value);
        Assert.Equal(0, battle.UnitOf('F').Thermal.Value);
        Assert.Equal(9, battle.UnitOf('F').EquippedAmmunition?.Quantity);
    }

    [Fact]
    public void FireArrow_OnMiss_ChangesNoThermal_ButIsSpent()
    {
        var battle = ArcherVsDummy(["F...c"], rolls: [2]);
        Equip(battle, "fire_arrow");

        var result = Use(battle, Shoot, new GridPos(4, 0));

        Assert.DoesNotContain(result.Events, e => e is ResourceChanged { Pool: PoolKind.Thermal });
        Assert.Equal(0, battle.UnitOf('c').Thermal.Value);
        Assert.Equal(9, battle.UnitOf('F').EquippedAmmunition?.Quantity);
    }

    [Fact]
    public void FireArrow_PastTheLimit_Overloads_AndTheShootersIntellectLengthensOverheated()
    {
        // Three hits (d20 15, 1d6 1): thermal 3 → decays to 2 → 5 → decays to 4 → +3 passes +6: overload, 1d4 = 2.
        var archer = TestContent.Archer with { Attributes = new Attributes(2, 2, 2, 2) };
        var dice = new FixedDiceRoller(20, 1, 15, 1, 15, 1, 15, 1, 2);
        var battle = Started(["F...c"], dice, ('F', archer, P), ('c', TestContent.Dummy(hp: 30), E));
        Equip(battle, "fire_arrow");
        for (var shot = 0; shot < 2; shot++)
        {
            Use(battle, Shoot, new GridPos(4, 0));
            battle.EndTurn('F');
            battle.EndTurn('c');
        }

        var result = Use(battle, Shoot, new GridPos(4, 0));

        Assert.Contains(result.Events, e => e is ResourceChanged { Cause: ResourceChangeCause.Overload });
        var applied = Assert.Single(result.Events.OfType<ConditionApplied>());
        Assert.Equal(("overheated", 3), (applied.ConditionId, applied.Turns)); // 2 + Intellect 2 / 2
        Assert.Equal(0, battle.UnitOf('c').Thermal.Value);
        Assert.Equal(0, dice.Remaining);
    }

    // ---- Setup (test 10)

    [Theory]
    [InlineData("wrong-slot")]
    [InlineData("left-under-two-handed")]
    [InlineData("quantity-0")]
    [InlineData("weapon-stack")]
    [InlineData("not-carried")]
    [InlineData("duplicate-id")]
    public void Setup_RejectsBadInventories(string problem)
    {
        var bad = problem switch
        {
            "wrong-slot" => TestContent.Archer with
            {
                Equipment = new Dictionary<EquipmentSlot, string> { [EquipmentSlot.LeftHand] = "arrow" },
            },
            "left-under-two-handed" => TestContent.Archer with
            {
                Items = [new(TestContent.Shortbow), new(OffHandDagger)],
                Equipment = new Dictionary<EquipmentSlot, string>
                {
                    [EquipmentSlot.RightHand] = "shortbow",
                    [EquipmentSlot.LeftHand] = "dagger",
                },
            },
            "quantity-0" => TestContent.Archer with { Items = [new(TestContent.Shortbow), new(TestContent.Arrow, 0)] },
            "weapon-stack" => TestContent.Archer with { Items = [new(TestContent.Shortbow, 2)] },
            "not-carried" => TestContent.Fighter with { Equipment = TestContent.InHand("axe") },
            _ => TestContent.Armed(weapons: [TestContent.Longsword, TestContent.Longsword]),
        };

        Assert.Throws<ArgumentException>(() => Create(["F.c"], new FixedDiceRoller(),
            ('F', bad, P), ('c', TestContent.Dummy(), E)));
    }
}
