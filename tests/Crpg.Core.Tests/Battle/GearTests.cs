using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Armor, shields and worn gear (Rulebook §8.8, §8.9) and the playstyle consumables (Rulebook §8.4). 'A' is a hero with
/// no attributes (Defense 10, Stride 6, Kinetic max 8, Heat max 7) and acts first; 'c' is a 30 HP dummy.
/// </summary>
public sealed class GearTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly GearDefinition ChainShirt = Gear("chain_shirt", EquipmentSlot.Chest, new() { Defense = 5 });
    private static readonly GearDefinition ScaleMail = Gear("scale_mail", EquipmentSlot.Chest, new() { Defense = 6, Stride = -1 });
    private static readonly GearDefinition Buckler = Gear("buckler", EquipmentSlot.LeftHand, new() { Defense = 1 });
    private static readonly GearDefinition TowerShield =
        Gear("tower_shield", EquipmentSlot.LeftHand, new() { Defense = 2, Stride = -1 });

    private static readonly GearDefinition Greaves = Gear("momentum_greaves", EquipmentSlot.Feet, new() { KineticPerStride = 1 });
    private static readonly GearDefinition Torc = Gear("salamander_torc", EquipmentSlot.Neck, new() { HeatMax = 2 });
    private static readonly GearDefinition Circlet = Gear("conductors_circlet", EquipmentSlot.Head, new() { JumpRange = 1 });

    private static readonly ConsumableDefinition KineticTonic = Consumable("kinetic_tonic", new GainKineticEffect(3));
    private static readonly ConsumableDefinition TemperingDraught = Consumable("tempering_draught", new TemperEffect(3));
    private static readonly ConsumableDefinition StaticPhial = Consumable("static_phial", new GainConditionEffect("charged"));
    private static readonly ConsumableDefinition HardeningDraught =
        Consumable("hardening_draught", new GainConditionEffect("hardened"));

    private static GearDefinition Gear(string id, EquipmentSlot slot, GearBonuses bonuses) =>
        new(id, id, [slot]) { Bonuses = bonuses };

    private static ConsumableDefinition Consumable(string id, ConsumableEffect effect) =>
        new(id, id, [effect]) { Cost = new ItemUseCost(1) };

    /// <summary>A hero with <paramref name="items"/>; the gear among them starts equipped, the rest in the bag.</summary>
    private static UnitDefinition Hero(IEnumerable<ItemStack> items, params ItemDefinition[] equipped) =>
        new("hero", "Hero", 10, 10, 6, default, items.ToList(), [],
            equipped.ToDictionary(i => i.Slots[0], i => i.Id));

    private static UnitDefinition Hero(params ItemDefinition[] equipped) =>
        Hero(equipped.Select(i => new ItemStack(i)), equipped);

    private static TestBattle Battle(UnitDefinition hero, params int[] rolls) =>
        Started(["A.....c"], new FixedDiceRoller([20, 1, .. rolls]), ('A', hero, P), ('c', TestContent.Dummy(hp: 30), E));

    private static CommandResult UseItem(TestBattle battle, string itemId) =>
        battle.Engine.Execute(new UseItemCommand(Id('A'), itemId));

    // ---- Armor and shields (Rulebook §8.8)

    [Fact]
    public void ArmorAndShield_AddToTheBaseDefense()
    {
        var battle = Battle(Hero(ChainShirt, Buckler));

        var hero = battle.UnitOf('A');
        Assert.Equal(16, hero.Defense);
        Assert.Equal(6, hero.Stride);
        Assert.Equal(16, hero.CurrentDefense());
    }

    [Fact]
    public void HeavyGear_LowersStride_OnePerPiece()
    {
        var battle = Battle(Hero(ScaleMail, TowerShield));

        Assert.Equal(18, battle.UnitOf('A').Defense);
        Assert.Equal(4, battle.UnitOf('A').Stride);
    }

    [Fact]
    public void TakingArmorOff_RemovesItsDefense_AndCostsAToken()
    {
        var battle = Battle(Hero(ChainShirt));

        var result = battle.Engine.Execute(new UnequipItemCommand(Id('A'), EquipmentSlot.Chest));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(10, battle.UnitOf('A').Defense);
        Assert.Equal(2, battle.UnitOf('A').Resources.Tokens);
    }

    [Fact]
    public void ATwoHandedWeapon_PutsTheShieldBackInTheBag()
    {
        var battle = Battle(Hero([new ItemStack(Buckler), new ItemStack(TestContent.Javelin)], Buckler));

        var result = battle.Engine.Execute(new EquipItemCommand(Id('A'), "javelin"));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(10, battle.UnitOf('A').Defense);
        Assert.Contains(battle.UnitOf('A').Inventory.Bag, s => s.Id == "buckler");
        Assert.Equal(ValidationReason.HandBlocked,
            battle.Engine.Validate(new EquipItemCommand(Id('A'), "buckler")).Reason);
    }

    [Fact]
    public void ConditionBonuses_AddOnTopOfArmor()
    {
        var battle = Battle(Hero([new ItemStack(ChainShirt), new ItemStack(HardeningDraught)], ChainShirt));

        Assert.True(UseItem(battle, "hardening_draught").IsAccepted);

        Assert.Equal(17, battle.UnitOf('A').CurrentDefense()); // 10 + 5 armor + 2 Hardened
    }

    // ---- Worn gear (Rulebook §8.9)

    [Fact]
    public void MomentumGreaves_ALongStrideGivesThreeKinetic()
    {
        var withGreaves = Battle(TestContent.WithKineticPool(Hero(Greaves)));
        var without = Battle(TestContent.WithKineticPool(Hero()));

        Assert.True(withGreaves.Move('A', new GridPos(3, 0)).IsAccepted);
        Assert.True(without.Move('A', new GridPos(3, 0)).IsAccepted);

        Assert.Equal(3, withGreaves.UnitOf('A').Kinetic.Value);
        Assert.Equal(2, without.UnitOf('A').Kinetic.Value);
    }

    [Fact]
    public void SalamanderTorc_RaisesTheHeatMaximum_AndTakingItOffLowersHeatToIt()
    {
        var stoke = TestContent.Stoke(5);
        var caster = TestContent.Arcwright() with
        {
            Spells = [stoke],
            Items = [new ItemStack(Torc)],
            Equipment = new Dictionary<EquipmentSlot, string> { [EquipmentSlot.Neck] = Torc.Id },
        };
        var battle = Started(["Ac"], new FixedDiceRoller([20, 1]), ('A', caster, P), ('c', TestContent.Dummy(hp: 30), E));
        Assert.Equal(9, battle.UnitOf('A').Heat.Max);
        battle.Use('A', stoke, 'A');
        battle.Use('A', stoke, 'A');
        Assert.Equal(9, battle.UnitOf('A').Heat.Value); // past 7, under the torc

        var result = battle.Engine.Execute(new UnequipItemCommand(Id('A'), EquipmentSlot.Neck));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal((7, 7), (battle.UnitOf('A').Heat.Value, battle.UnitOf('A').Heat.Max));
    }

    [Fact]
    public void ConductorsCirclet_LightningJumpsOneCellFarther()
    {
        var spell = TestContent.ArcDischarge.Spell!;

        Assert.Equal(spell.JumpRange + 1, Lightning.JumpRange(spell, Battle(Hero(Circlet)).UnitOf('A')));
        Assert.Equal(spell.JumpRange, Lightning.JumpRange(spell, Battle(Hero()).UnitOf('A')));
        Assert.Equal(0, Lightning.JumpRange(TestContent.LabBolt.Spell!, Battle(Hero(Circlet)).UnitOf('A')));
    }

    // ---- Playstyle consumables (Rulebook §8.4)

    [Fact]
    public void KineticTonic_IsRefused_WithoutTheKineticPool()
    {
        var battle = Battle(Hero([new ItemStack(KineticTonic)])); // knows no Kinetic or Gravity spell (Rulebook §9.2)

        Assert.Equal(ValidationReason.NoEffect,
            battle.Engine.Validate(new UseItemCommand(Id('A'), "kinetic_tonic")).Reason);
    }

    [Fact]
    public void KineticTonic_GainsThree_ReachingTheMaximumCharges_AndNotAtTheMaximum()
    {
        var battle = Battle(TestContent.WithKineticPool(Hero([new ItemStack(KineticTonic, 4)])));

        Assert.True(UseItem(battle, "kinetic_tonic").IsAccepted);
        Assert.Equal(3, battle.UnitOf('A').Kinetic.Value);
        Assert.Equal(2, battle.UnitOf('A').Resources.Tokens);
        Assert.True(UseItem(battle, "kinetic_tonic").IsAccepted);
        Assert.True(UseItem(battle, "kinetic_tonic").IsAccepted);

        Assert.Equal(8, battle.UnitOf('A').Kinetic.Value);
        Assert.True(battle.UnitOf('A').HasCondition("charged"));
        battle.EndTurn('A');
        battle.EndTurn('c');
        Assert.Equal(ValidationReason.NoEffect,
            battle.Engine.Validate(new UseItemCommand(Id('A'), "kinetic_tonic")).Reason);
    }

    [Fact]
    public void TemperingDraught_GainsThreeHeat_UpToTheMaximum()
    {
        var stoke = TestContent.Stoke(5);
        var caster = TestContent.Arcwright() with { Spells = [stoke], Items = [new ItemStack(TemperingDraught, 2)] };
        var battle = Started(["Ac"], new FixedDiceRoller([20, 1]), ('A', caster, P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', stoke, 'A');

        Assert.True(UseItem(battle, "tempering_draught").IsAccepted);

        Assert.Equal(7, battle.UnitOf('A').Heat.Value); // 5 + 3, capped at 7
        Assert.Equal(new ItemStack(TemperingDraught, 1), Assert.Single(battle.UnitOf('A').Inventory.Bag));
        Assert.Equal(ValidationReason.NoEffect, battle.Engine.Validate(new UseItemCommand(Id('A'), "tempering_draught")).Reason);
    }

    [Fact]
    public void TemperingDraught_DoesNothing_WithoutTheHeatPool()
    {
        var battle = Battle(Hero([new ItemStack(TemperingDraught)]));

        Assert.Equal(ValidationReason.NoEffect, battle.Engine.Validate(new UseItemCommand(Id('A'), "tempering_draught")).Reason);
    }

    [Fact]
    public void StaticPhial_Charges_AndNotWhileCharged()
    {
        var battle = Battle(Hero([new ItemStack(StaticPhial, 2)]));

        Assert.True(UseItem(battle, "static_phial").IsAccepted);

        Assert.True(battle.UnitOf('A').HasCondition("charged"));
        Assert.Equal(ValidationReason.NoEffect, battle.Engine.Validate(new UseItemCommand(Id('A'), "static_phial")).Reason);
    }

    [Fact]
    public void HardeningDraught_GivesHardened_OnItsOwnClock()
    {
        var battle = Battle(Hero([new ItemStack(HardeningDraught, 2)]));

        Assert.True(UseItem(battle, "hardening_draught").IsAccepted);

        var hardened = Assert.Single(battle.UnitOf('A').Conditions);
        Assert.Equal("hardened", hardened.Definition.Id);
        Assert.Equal(Id('A'), hardened.Clock);
        Assert.Equal(12, battle.UnitOf('A').CurrentDefense());
        Assert.Equal(ValidationReason.NoEffect, battle.Engine.Validate(new UseItemCommand(Id('A'), "hardening_draught")).Reason);
    }

    [Fact]
    public void PlaystyleConsumables_OnlyInCombat()
    {
        var parsed = TestMap.Parse(["A........g"]);
        var engine = new BattleEngine(
            new BattleSetup(parsed.Map,
            [
                new UnitPlacement(Id('A'), Hero([new ItemStack(KineticTonic), new ItemStack(ChainShirt)]), P, parsed.At('A')),
                new UnitPlacement(Id('g'), TestContent.Dummy(), E, parsed.At('g'), Facing.East),
            ], Mode: BattleMode.Exploration),
            new FixedDiceRoller(), AlwaysReact);
        engine.Start();

        Assert.Equal(ValidationReason.NotInCombat, engine.Validate(new UseItemCommand(Id('A'), "kinetic_tonic")).Reason);
        Assert.True(engine.Execute(new EquipItemCommand(Id('A'), "chain_shirt")).IsAccepted); // gear: free while exploring
        Assert.Equal(15, engine.State.GetUnit(Id('A')).Defense);
    }

    // ---- Setup (Rulebook §8.8)

    [Fact]
    public void Setup_GearInTheRightHand_Throws()
    {
        var sword = Gear("bad", EquipmentSlot.RightHand, new() { Defense = 1 });

        Assert.ThrowsAny<Exception>(() => Battle(Hero(sword)));
    }
}
