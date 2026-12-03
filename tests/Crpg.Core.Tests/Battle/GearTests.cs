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
/// no attributes (Defense 10, Stride 6, Kinetic max 8, Thermal limit 6) and acts first; 'c' is a 30 HP dummy.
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
    private static readonly GearDefinition Torc = Gear("salamander_torc", EquipmentSlot.Neck, new() { ThermalLimit = 2 });
    private static readonly GearDefinition Circlet = Gear("conductors_circlet", EquipmentSlot.Head, new() { JumpRange = 1 });
    private static readonly GearDefinition Gauntlets = Gear("masons_gauntlets", EquipmentSlot.Hands, new() { StoneDiscount = 1 });

    private static readonly ConsumableDefinition KineticTonic = Consumable("kinetic_tonic", new GainKineticEffect(3));
    private static readonly ConsumableDefinition TemperingDraught = Consumable("tempering_draught", new TemperEffect(4));
    private static readonly ConsumableDefinition StaticPhial = Consumable("static_phial", new GainConditionEffect("charged"));
    private static readonly ConsumableDefinition StoneskinDraught =
        Consumable("stoneskin_draught", new GainConditionEffect("stoneskin"));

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
        Assert.Equal(16, hero.DefenseAgainst(Delivery.Melee));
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
        var battle = Battle(Hero([new ItemStack(ChainShirt), new ItemStack(StoneskinDraught)], ChainShirt));

        Assert.True(UseItem(battle, "stoneskin_draught").IsAccepted);

        Assert.Equal(17, battle.UnitOf('A').DefenseAgainst(Delivery.Ranged)); // 10 + 5 armor + 2 Stoneskin
    }

    // ---- Worn gear (Rulebook §8.9)

    [Fact]
    public void MomentumGreaves_ALongStrideGivesThreeKinetic()
    {
        var withGreaves = Battle(Hero(Greaves));
        var without = Battle(Hero());

        Assert.True(withGreaves.Move('A', new GridPos(3, 0)).IsAccepted);
        Assert.True(without.Move('A', new GridPos(3, 0)).IsAccepted);

        Assert.Equal(3, withGreaves.UnitOf('A').Kinetic.Value);
        Assert.Equal(2, without.UnitOf('A').Kinetic.Value);
    }

    [Fact]
    public void SalamanderTorc_RaisesTheThermalLimit_AndTakingItOffClampsWithoutOverload()
    {
        // Ice Grasp warms its caster by 3 even on a Miss (natural 1s); Thermal decays 1 at the end of each own turn.
        var caster = TestContent.Arcwright() with { Items = [new ItemStack(Torc)], Equipment = new Dictionary<EquipmentSlot, string> { [EquipmentSlot.Neck] = Torc.Id } };
        var battle = Started(["Ac"], new FixedDiceRoller([20, 1, 1, 1, 1]),
            ('A', caster, P), ('c', TestContent.Dummy(hp: 30), E));
        Assert.Equal((-8, 8), (battle.UnitOf('A').Thermal.Min, battle.UnitOf('A').Thermal.Max));
        for (var turn = 0; turn < 2; turn++)
        {
            Assert.True(battle.Use('A', TestContent.IceGrasp, 'c').IsAccepted);
            battle.EndTurn('A');
            battle.EndTurn('c');
        }

        Assert.True(battle.Use('A', TestContent.IceGrasp, 'c').IsAccepted);
        Assert.Equal(7, battle.UnitOf('A').Thermal.Value); // past 6, safe under the torc
        Assert.Equal(20, battle.UnitOf('A').Hp);

        var result = battle.Engine.Execute(new UnequipItemCommand(Id('A'), EquipmentSlot.Neck));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal((6, 6), (battle.UnitOf('A').Thermal.Value, battle.UnitOf('A').Thermal.Max));
        Assert.Equal(20, battle.UnitOf('A').Hp);
        Assert.Empty(battle.UnitOf('A').Conditions);
    }

    [Fact]
    public void ConductorsCirclet_LightningJumpsOneCellFarther()
    {
        var spell = TestContent.ArcDischarge.Spell!;

        Assert.Equal(spell.JumpRange + 1, Lightning.JumpRange(spell, Battle(Hero(Circlet)).UnitOf('A')));
        Assert.Equal(spell.JumpRange, Lightning.JumpRange(spell, Battle(Hero()).UnitOf('A')));
        Assert.Equal(0, Lightning.JumpRange(TestContent.ThermalBolt.Spell!, Battle(Hero(Circlet)).UnitOf('A')));
    }

    [Fact]
    public void MasonsGauntlets_StoneCostsOneLess_AtLeastOne()
    {
        var mason = Battle(Hero(Gauntlets)).UnitOf('A');
        var plain = Battle(Hero()).UnitOf('A');

        Assert.Equal(1, new StoneAndManaCost(2, 1).StoneFor(mason));
        Assert.Equal(4, new StoneAndManaCost(5, 3).StoneFor(mason));
        Assert.Equal(1, new StoneAndManaCost(1, 1).StoneFor(mason));
        Assert.Equal(2, new StoneAndManaCost(2, 1).StoneFor(plain));
    }

    [Fact]
    public void MasonsGauntlets_StoneskinTakesOneCell()
    {
        var mason = TestContent.Arcwright() with
        {
            Items = [new ItemStack(Gauntlets)],
            Equipment = new Dictionary<EquipmentSlot, string> { [EquipmentSlot.Hands] = Gauntlets.Id },
            Spells = [TestContent.Stoneskin],
        };
        var battle = Started(["....", ".A..", "...c"], new FixedDiceRoller([20, 1]),
            ('A', mason, P), ('c', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('A', TestContent.Stoneskin, 'A');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Single(battle.State.Ground.CellsWith(GroundState.Rubble));
    }

    // ---- Playstyle consumables (Rulebook §8.4)

    [Fact]
    public void KineticTonic_GainsThree_ReachingTheMaximumCharges_AndNotAtTheMaximum()
    {
        var battle = Battle(Hero([new ItemStack(KineticTonic, 4)]));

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
    public void TemperingDraught_MovesThermalTowardZero_NotPastIt()
    {
        var caster = TestContent.Arcwright() with { Items = [new ItemStack(TemperingDraught, 2)] };
        var battle = Started(["Ac"], new FixedDiceRoller([20, 1, 1]), ('A', caster, P), ('c', TestContent.Dummy(hp: 30), E));
        Assert.Equal(ValidationReason.NoEffect, battle.Engine.Validate(new UseItemCommand(Id('A'), "tempering_draught")).Reason);
        Assert.True(battle.Use('A', TestContent.IceGrasp, 'c').IsAccepted);
        Assert.Equal(3, battle.UnitOf('A').Thermal.Value);

        Assert.True(UseItem(battle, "tempering_draught").IsAccepted);

        Assert.Equal(0, battle.UnitOf('A').Thermal.Value);
        Assert.Equal(new ItemStack(TemperingDraught, 1), Assert.Single(battle.UnitOf('A').Inventory.Bag));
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
    public void StoneskinDraught_GivesStoneskin_OnItsOwnClock()
    {
        var battle = Battle(Hero([new ItemStack(StoneskinDraught, 2)]));

        Assert.True(UseItem(battle, "stoneskin_draught").IsAccepted);

        var stoneskin = Assert.Single(battle.UnitOf('A').Conditions);
        Assert.Equal("stoneskin", stoneskin.Definition.Id);
        Assert.Equal(Id('A'), stoneskin.Clock);
        Assert.Equal(12, battle.UnitOf('A').DefenseAgainst(Delivery.Melee));
        Assert.Equal(ValidationReason.NoEffect, battle.Engine.Validate(new UseItemCommand(Id('A'), "stoneskin_draught")).Reason);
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
