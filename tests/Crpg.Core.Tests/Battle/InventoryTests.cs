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

/// <summary>Items, equipment slots, thrown weapons and ammunition (Rulebook §8).</summary>
public sealed class InventoryTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly AbilityId Slash = new("slash");
    private static readonly AbilityId Unarmed = RulesConfig.Default.UnarmedStrike.Id;
    private static readonly AbilityId Thrust = new("thrust");
    private static readonly AbilityId Hurl = new("hurl");
    private static readonly AbilityId Shoot = new("shoot");

    /// <summary>A one-handed weapon that can also be held in the left hand (dual wielding).</summary>
    private static readonly WeaponDefinition OffHandDagger =
        TestContent.Dagger with { Slots = [EquipmentSlot.RightHand, EquipmentSlot.LeftHand] };

    private static TestBattle VanguardVsDummy(string[] rows, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]),
            ('F', TestContent.Vanguard, P), ('c', TestContent.Dummy(hp: 30), E));

    private static TestBattle EmberwardenVsDummy(string[] rows, UnitDefinition? emberwarden = null, int targetHp = 30, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]),
            ('F', emberwarden ?? TestContent.Emberwarden, P), ('c', TestContent.Dummy(hp: targetHp), E));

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
        var inventory = InventoryOf(EmberwardenVsDummy(["F...c"]));

        Assert.Equal("recurve_bow", inventory.Weapon?.Id);
        Assert.Equal(new ItemStack(TestContent.Arrow, 20), inventory.Ammunition);
        Assert.Equal(new[] { "dagger", "thermite_arrow" }, inventory.Bag.Select(s => s.Id));
        Assert.True(inventory.IsLeftHandBlocked);
    }

    // ---- Equipping (tests 1–4)

    [Fact]
    public void Equip_SwapsTheUsableAbilities_AndReturnsTheOldWeaponToTheBag()
    {
        var battle = VanguardVsDummy(["F...c"]);

        var result = Equip(battle, "javelin");

        Assert.Equal(
            new IBattleEvent[]
            {
                new ItemUnequipped(Id('F'), "longsword", EquipmentSlot.RightHand),
                new ItemEquipped(Id('F'), "javelin", EquipmentSlot.RightHand),
            },
            result.Events);
        Assert.Equal("javelin", battle.UnitOf('F').EquippedWeapon?.Id);
        Assert.Equal(new[] { "longsword" }, InventoryOf(battle).Bag.Select(s => s.Id));
        Assert.Equal(new[] { Thrust, Hurl }, battle.UnitOf('F').Abilities.Where(a => !a.IsAid).Select(a => a.Id));
        Assert.Equal(ValidationReason.UnknownAbility, Use(battle, Slash, new GridPos(4, 0)).Reason);
    }

    [Fact]
    public void Equip_IntoASlotTheItemDoesNotList_IsRejected()
    {
        var battle = VanguardVsDummy(["F...c"]);

        Assert.Equal(ValidationReason.WrongSlot, Equip(battle, "javelin", EquipmentSlot.LeftHand).Reason);
        Assert.Equal(ValidationReason.WrongSlot, Equip(battle, "javelin", EquipmentSlot.Head).Reason);
    }

    [Fact]
    public void Equip_WithoutASlot_UsesTheFirstFreeSlotOfTheList()
    {
        var vanguard = TestContent.Vanguard with { Items = UnitDefinition.Carry(TestContent.Longsword, OffHandDagger) };
        var battle = Started(["F...c"], new FixedDiceRoller(20, 1), ('F', vanguard, P), ('c', TestContent.Dummy(), E));

        var result = Equip(battle, "dagger");

        Assert.Equal(new ItemEquipped(Id('F'), "dagger", EquipmentSlot.LeftHand), Assert.Single(result.Events));
        Assert.Equal("longsword", InventoryOf(battle).Weapon?.Id);
        Assert.Equal(new[] { Slash }, battle.UnitOf('F').Abilities.Where(a => !a.IsAid).Select(a => a.Id)); // the left hand grants nothing yet
    }

    [Fact]
    public void TwoHanded_EmptiesTheLeftHand_AndBlocksIt()
    {
        var vanguard = TestContent.Vanguard with
        {
            Items = UnitDefinition.Carry(TestContent.Longsword, OffHandDagger, TestContent.Javelin),
            Equipment = new Dictionary<EquipmentSlot, string>
            {
                [EquipmentSlot.RightHand] = "longsword",
                [EquipmentSlot.LeftHand] = "dagger",
            },
        };
        var battle = Started(["F...c"], new FixedDiceRoller(20, 1), ('F', vanguard, P), ('c', TestContent.Dummy(), E));

        var result = Equip(battle, "javelin");

        Assert.Equal(
            new IBattleEvent[]
            {
                new ItemUnequipped(Id('F'), "longsword", EquipmentSlot.RightHand),
                new ItemUnequipped(Id('F'), "dagger", EquipmentSlot.LeftHand),
                new ItemEquipped(Id('F'), "javelin", EquipmentSlot.RightHand),
            },
            result.Events);
        Assert.Null(InventoryOf(battle).InSlot(EquipmentSlot.LeftHand));
        Assert.Equal(ValidationReason.HandBlocked, Equip(battle, "dagger", EquipmentSlot.LeftHand).Reason);
    }

    [Fact]
    public void Unequip_ReturnsTheItemToTheBag_AndTheRightHandLeavesTheUnitUnarmed()
    {
        var battle = VanguardVsDummy(["F...c"]);

        var result = Unequip(battle, EquipmentSlot.RightHand);

        Assert.Equal(new ItemUnequipped(Id('F'), "longsword", EquipmentSlot.RightHand), Assert.Single(result.Events));
        Assert.Null(battle.UnitOf('F').EquippedWeapon);
        Assert.Equal(new[] { Unarmed }, battle.UnitOf('F').Abilities.Where(a => !a.IsAid).Select(a => a.Id)); // only the Strike (Rulebook §8.1)
        Assert.Equal(new[] { "javelin", "longsword" }, InventoryOf(battle).Bag.Select(s => s.Id));
        Assert.Equal(ValidationReason.SlotEmpty, Unequip(battle, EquipmentSlot.RightHand).Reason);
    }

    [Fact]
    public void Equip_CostsOneToken_ByDefault()
    {
        var battle = VanguardVsDummy(["F...c"]);

        Assert.True(Equip(battle, "javelin").IsAccepted); // a swap is one equip

        Assert.Equal(new TurnResources(0, 2, 0), battle.UnitOf('F').Resources);
        Assert.True(Unequip(battle, EquipmentSlot.RightHand).IsAccepted);
        Assert.True(Equip(battle, "longsword").IsAccepted);
        Assert.Equal(ValidationReason.NoTokensLeft, Unequip(battle, EquipmentSlot.RightHand).Reason);
    }

    [Fact]
    public void Equip_CostComesFromRulesConfig()
    {
        var parsed = TestMap.Parse("F...c");
        var rules = RulesConfig.Default with { EquipTokenCost = 2 };
        var setup = new BattleSetup(parsed.Map,
        [
            new UnitPlacement(Id('F'), TestContent.Vanguard, P, parsed.At('F')),
            new UnitPlacement(Id('c'), TestContent.Dummy(), E, parsed.At('c')),
        ], rules);
        var engine = new BattleEngine(setup, new FixedDiceRoller(20, 1));
        engine.Start();

        engine.Execute(new EquipItemCommand(Id('F'), "javelin"));
        var second = engine.Execute(new EquipItemCommand(Id('F'), "longsword"));

        Assert.Equal(new TurnResources(0, 1, 0), engine.State.GetUnit(Id('F')).Resources);
        Assert.Equal(ValidationReason.NoTokensLeft, second.Reason);
    }

    [Theory]
    [InlineData("longsword", ValidationReason.AlreadyEquipped)]
    [InlineData("recurve_bow", ValidationReason.ItemNotCarried)]
    public void Equip_Invalid_IsRejected(string item, ValidationReason expected)
    {
        Assert.Equal(expected, Equip(VanguardVsDummy(["F...c"]), item).Reason);
    }

    [Fact]
    public void Equip_OnAnotherUnitsTurn_IsRejected()
    {
        var battle = VanguardVsDummy(["F...c"]);

        Assert.Equal(ValidationReason.NotYourTurn, battle.Engine.Execute(new EquipItemCommand(Id('c'), "x")).Reason);
    }

    // ---- Thrown weapons (test 9)

    [Fact]
    public void Hurl_RemovesTheJavelin_HitOrMiss_AndLeavesTheUnitUnarmed()
    {
        var battle = VanguardVsDummy(["F...c"], 2);
        Equip(battle, "javelin");

        var result = Use(battle, Hurl, new GridPos(4, 0));

        Assert.IsType<AbilityUsed>(result.Events[0]);
        Assert.Equal(new ItemConsumed(Id('F'), "javelin", EquipmentSlot.RightHand, 0), result.Events[1]);
        Assert.False(Assert.IsType<AttackRolled>(result.Events[3]).Hit);
        var vanguard = battle.UnitOf('F');
        Assert.Null(vanguard.EquippedWeapon);
        Assert.Equal(new[] { "longsword" }, vanguard.Inventory.Bag.Select(s => s.Id));
        Assert.Equal(new[] { Unarmed }, vanguard.Abilities.Where(a => !a.IsAid).Select(a => a.Id));
    }

    [Fact]
    public void AfterThrowing_TheUnitCanEquipAnotherWeapon()
    {
        var battle = VanguardVsDummy(["F...c"], 15, 3);
        Equip(battle, "javelin");
        Use(battle, Hurl, new GridPos(4, 0));
        battle.EndTurn('F');
        battle.EndTurn('c');

        Assert.True(Equip(battle, "longsword").IsAccepted);
        Assert.Equal(ValidationReason.ItemNotCarried, Equip(battle, "javelin").Reason);
    }

    [Fact]
    public void RejectedHurl_KeepsTheJavelin()
    {
        var battle = VanguardVsDummy(["F........c"]);
        Equip(battle, "javelin");

        Assert.Equal(ValidationReason.OutOfRange, Use(battle, Hurl, new GridPos(9, 0)).Reason);
        Assert.Equal("javelin", battle.UnitOf('F').EquippedWeapon?.Id);
    }

    [Fact]
    public void Thrust_DoesNotConsumeTheJavelin()
    {
        var battle = VanguardVsDummy(["Fc"], 15, 3);
        Equip(battle, "javelin");

        Assert.True(Use(battle, Thrust, new GridPos(1, 0)).IsAccepted);
        Assert.Equal("javelin", battle.UnitOf('F').EquippedWeapon?.Id);
    }

    // ---- Ammunition (tests 5–8)

    [Fact]
    public void Shoot_WithoutAmmunition_IsRejected_AndRollsNothing()
    {
        var emberwarden = TestContent.Emberwarden with
        {
            Equipment = TestContent.InHand("recurve_bow"),
        };
        var dice = new FixedDiceRoller(20, 1, 15, 3);
        var battle = Started(["F...c"], dice, ('F', emberwarden, P), ('c', TestContent.Dummy(hp: 30), E));

        Assert.Equal(ValidationReason.NoAmmunition, Use(battle, Shoot, new GridPos(4, 0)).Reason);
        Assert.Equal(2, dice.Remaining);
        Assert.Empty(battle.Engine.GetTargetingArea(Id('F'), Shoot).ValidTargets);
    }

    [Fact]
    public void Shoot_SpendsOneArrow_HitOrMiss()
    {
        var battle = EmberwardenVsDummy(["F...c"], rolls: [2]);

        var result = Use(battle, Shoot, new GridPos(4, 0));

        Assert.Equal(new ItemConsumed(Id('F'), "arrow", EquipmentSlot.Ammunition, 19), result.Events[1]);
        Assert.False(Assert.IsType<AttackRolled>(result.Events[3]).Hit);
        Assert.Equal(19, battle.UnitOf('F').EquippedAmmunition?.Quantity);
    }

    [Fact]
    public void LastArrow_EmptiesTheSlot_AndArrowsInTheBagAreNotLoaded()
    {
        var emberwarden = TestContent.Emberwarden with
        {
            Items = [new(TestContent.RecurveBow), new(TestContent.Arrow, 1), new(TestContent.ThermiteArrow, 10)],
        };
        var battle = EmberwardenVsDummy(["F...c"], emberwarden, rolls: [2]);

        Use(battle, Shoot, new GridPos(4, 0));
        battle.EndTurn('F');
        battle.EndTurn('c');

        Assert.Null(battle.UnitOf('F').EquippedAmmunition);
        Assert.Equal(new ItemStack(TestContent.ThermiteArrow, 10), Assert.Single(InventoryOf(battle).Bag));
        Assert.Equal(ValidationReason.NoAmmunition, Use(battle, Shoot, new GridPos(4, 0)).Reason);
    }

    [Fact]
    public void EquippingAmmunition_SwapsTheStacks()
    {
        var battle = EmberwardenVsDummy(["F...c"]);

        var result = Equip(battle, "thermite_arrow");

        Assert.Equal(new ItemEquipped(Id('F'), "thermite_arrow", EquipmentSlot.Ammunition), result.Events[^1]);
        Assert.Equal(new ItemStack(TestContent.ThermiteArrow, 10), battle.UnitOf('F').EquippedAmmunition);
        Assert.Contains(new ItemStack(TestContent.Arrow, 20), InventoryOf(battle).Bag);
    }

    [Fact]
    public void ThermiteArrow_OnHit_DealsNormalDamage_ThenHeatsTheTarget()
    {
        // d20 15 hits; 1d6 = 3 + Might 2 = 5.
        var battle = EmberwardenVsDummy(["F...c"], rolls: [15, 3]);
        Equip(battle, "thermite_arrow");

        var result = Use(battle, Shoot, new GridPos(4, 0));

        Assert.Equal(5, Assert.Single(result.Events.OfType<DamageDealt>()).Amount);
        var heat = Assert.Single(result.Events.OfType<ResourceChanged>(), e => e.Unit == Id('c'));
        Assert.Equal((PoolKind.Thermal, 3), (heat.Pool, heat.Delta));
        Assert.Equal(3, battle.UnitOf('c').Thermal.Value);
        Assert.Equal(0, battle.UnitOf('F').Thermal.Value);
        Assert.Equal(9, battle.UnitOf('F').EquippedAmmunition?.Quantity);
    }

    [Fact]
    public void ThermiteArrow_OnMiss_ChangesNoThermal_ButIsSpent()
    {
        var battle = EmberwardenVsDummy(["F...c"], rolls: [2]);
        Equip(battle, "thermite_arrow");

        var result = Use(battle, Shoot, new GridPos(4, 0));

        Assert.DoesNotContain(result.Events, e => e is ResourceChanged { Pool: PoolKind.Thermal });
        Assert.Equal(0, battle.UnitOf('c').Thermal.Value);
        Assert.Equal(9, battle.UnitOf('F').EquippedAmmunition?.Quantity);
    }

    [Fact]
    public void ThermiteArrow_PastTheLimit_Overloads()
    {
        // Three hits (d20 15, 1d6 1): thermal 3 → decays to 2 → 5 → decays to 4 → +3 passes +6: overload, 1d4 = 2.
        var emberwarden = TestContent.Emberwarden with { Attributes = new Attributes(2, 2, 2, 2) };
        var dice = new FixedDiceRoller(20, 1, 15, 1, 15, 1, 15, 1, 2);
        var battle = Started(["F...c"], dice, ('F', emberwarden, P), ('c', TestContent.Dummy(hp: 30), E));
        Equip(battle, "thermite_arrow");
        for (var shot = 0; shot < 2; shot++)
        {
            Use(battle, Shoot, new GridPos(4, 0));
            battle.EndTurn('F');
            battle.EndTurn('c');
        }

        var result = Use(battle, Shoot, new GridPos(4, 0));

        Assert.Contains(result.Events, e => e is ResourceChanged { Cause: ResourceChangeCause.Overload });
        var applied = Assert.Single(result.Events.OfType<ConditionApplied>());
        Assert.Equal(("overheated", 2), (applied.ConditionId, applied.Turns)); // Intellect never lengthens it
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
            "wrong-slot" => TestContent.Emberwarden with
            {
                Equipment = new Dictionary<EquipmentSlot, string> { [EquipmentSlot.LeftHand] = "arrow" },
            },
            "left-under-two-handed" => TestContent.Emberwarden with
            {
                Items = [new(TestContent.RecurveBow), new(OffHandDagger)],
                Equipment = new Dictionary<EquipmentSlot, string>
                {
                    [EquipmentSlot.RightHand] = "recurve_bow",
                    [EquipmentSlot.LeftHand] = "dagger",
                },
            },
            "quantity-0" => TestContent.Emberwarden with { Items = [new(TestContent.RecurveBow), new(TestContent.Arrow, 0)] },
            "weapon-stack" => TestContent.Emberwarden with { Items = [new(TestContent.RecurveBow, 2)] },
            "not-carried" => TestContent.Vanguard with { Equipment = TestContent.InHand("axe") },
            _ => TestContent.Armed(weapons: [TestContent.Longsword, TestContent.Longsword]),
        };

        Assert.Throws<ArgumentException>(() => Create(["F.c"], new FixedDiceRoller(),
            ('F', bad, P), ('c', TestContent.Dummy(), E)));
    }
}
