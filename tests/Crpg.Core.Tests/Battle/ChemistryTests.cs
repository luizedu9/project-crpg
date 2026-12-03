using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// The Chemistry school (Rulebook §17), its Reagents (§8.5) and conditions (Venom Coating, Poisoned, Corroded; §7). 'A' is
/// the test mage (Might 2, Intellect 0, 10 mana, Defense 12, 20 HP) carrying 2 of each Reagent; other letters are 30 HP
/// dummies (Defense 12, Strike 1d6+2). <see cref="Mark"/> is a lab spell (no roll, no token, no mana) giving a unit
/// conditions. In maps <c>,</c> is water, <c>%</c> rubble, <c>&amp;</c> oil, <c>*</c> fire. Initiative rolls come first,
/// one per unit in argument order (A rolls 20).
/// </summary>
public sealed class ChemistryTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly ReagentDefinition Vitriol = new("vitriol", "Vitriol");
    private static readonly ReagentDefinition Naphtha = new("naphtha", "Naphtha");
    private static readonly ReagentDefinition Lime = new("lime", "Lime");
    private static readonly ReagentDefinition Salts = new("salts", "Salts");

    private static readonly AbilityDefinition AcidFlask = Chemical(TestContent.WithIntellect(TestContent.WithTokens(2,
        TestContent.Spell(
            "acid_flask", SpellSchool.Chemistry, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6", Cost(1, Vitriol), 0,
            new DamageEffect(DiceExpression.Parse("1d6")) { ObjectMultiplier = 2 },
            new ApplyConditionEffect("corroded")))));

    private static readonly AbilityDefinition Dissolve = Chemical(TestContent.WithIntellect(TestContent.WithTokens(2,
        TestContent.RequireTargetCondition("corroded", TestContent.Spell(
            "dissolve", SpellSchool.Chemistry, Delivery.Melee, 1, 1, TargetRule.Enemy, "3d6", Cost(2, Vitriol), 0,
            new DamageEffect(DiceExpression.Parse("3d6")), new RemoveConditionEffect("corroded"))))));

    private static readonly AbilityDefinition VenomCoating = TestContent.Spell(
        "venom_coating", SpellSchool.Chemistry, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1", Cost(1, Salts), 0,
        new ApplyConditionEffect("venom_coating")) with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Quicklime = Chemical(TestContent.WithIntellect(TestContent.WithTokens(2,
        TestContent.Spell(
            "quicklime", SpellSchool.Chemistry, Delivery.Ranged, 2, 6, TargetRule.Cell, "1d6", Cost(1, Lime), 0,
            new DamageEffect(DiceExpression.Parse("1d6")), new QuicklimeEffect(DiceExpression.Parse("1d6"), 2)))));

    private static readonly AbilityDefinition OilSlick = TestContent.WithTokens(2, TestContent.WithArea(new SquareArea(),
        TestContent.Spell(
            "oil_slick", SpellSchool.Chemistry, Delivery.Ranged, 1, 5, TargetRule.Cell, "1d1", Cost(1, Naphtha), 0,
            new OilEffect()))) with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition SmokePot = TestContent.WithTokens(2, TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell(
            "smoke_pot", SpellSchool.Chemistry, Delivery.Ranged, 2, 6, TargetRule.Cell, "1d1",
            new ReagentAndManaCost([new ReagentCost("naphtha", 1), new ReagentCost("lime", 1)], 1), 0,
            new SmokeEffect()))) with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Tincture = TestContent.WithTokens(2, TestContent.Spell(
        "tincture", SpellSchool.Chemistry, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d4", Cost(2, Salts), 0,
        new HealingEffect(DiceExpression.Parse("1d4")), new RemoveConditionEffect("poisoned")))
        with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Purge = TestContent.Spell(
        "purge", SpellSchool.Chemistry, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1", Cost(1, Lime), 0,
        new RemoveConditionEffect("poisoned"), new RemoveConditionEffect("corroded"), new RemoveConditionEffect("wet"),
        new RemoveConditionEffect("charged")) with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Refine = TestContent.Spell(
        "refine", SpellSchool.Chemistry, Delivery.Melee, 0, 0, TargetRule.Self, "1d1", new RubbleAndManaCost(2, 1), 0,
        new RefineEffect([Vitriol, Naphtha, Lime, Salts])) with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Neutralize = TestContent.Spell(
        "neutralize", SpellSchool.Chemistry, Delivery.Melee, 0, 3, TargetRule.SelfOrAlly, "1d1", Cost(1, Lime), 0,
        new NeutralizeEffect(["corroded", "poisoned"])) with { Cost = AbilityCost.Reaction, Attack = AttackAttribute.None };

    /// <summary>Lab spell: free, no roll, no sight, any unit within 9 gains <paramref name="conditions"/>.</summary>
    private static AbilityDefinition Mark(params string[] conditions) => TestContent.Spell(
        "mark_" + string.Join("_", conditions), SpellSchool.Electric, Delivery.Ranged, 0, 9, TargetRule.AnyUnit, "1d1",
        new ManaCost(0), 0, conditions.Select(c => (SpellEffect)new ApplyConditionEffect(c)).ToArray())
        with { Attack = AttackAttribute.None, RequiresLineOfSight = false, Tokens = 0 };

    /// <summary>Lab spell: free, no roll, no sight: 1d1 + Might (3) to any unit within 9.</summary>
    private static readonly AbilityDefinition Hurt = TestContent.Spell(
        "hurt", SpellSchool.Electric, Delivery.Ranged, 0, 9, TargetRule.AnyUnit, "1d1", new ManaCost(0), 0,
        new DamageEffect(DiceExpression.Parse("1d1"))) with
        {
            Attack = AttackAttribute.None, RequiresLineOfSight = false, Tokens = 0,
        };

    private static ReagentAndManaCost Cost(int mana, ReagentDefinition reagent) =>
        new([new ReagentCost(reagent.Id, 1)], mana);

    private static AbilityDefinition Chemical(AbilityDefinition spell) => spell with { DamageType = DamageType.Chemical };

    private static IReadOnlyList<ItemStack> Reagents(int each = 2) =>
        [new(Vitriol, each), new(Naphtha, each), new(Lime, each), new(Salts, each)];

    private static UnitDefinition Chemist(params AbilityDefinition[] spells) =>
        TestContent.Arcwright() with { Items = Reagents(), Spells = spells };

    private static (char, UnitDefinition, Faction) Caster(params AbilityDefinition[] spells) => ('A', Chemist(spells), P);

    private static (char, UnitDefinition, Faction) Foe(char marker) => (marker, TestContent.Dummy(hp: 30), E);

    private static (char, UnitDefinition, Faction) Friend(char marker) => (marker, TestContent.Dummy(hp: 30), P);

    private static int Count(TestBattle battle, char marker, ReagentDefinition reagent) =>
        battle.UnitOf(marker).Inventory.CountInBag(reagent.Id);

    private static bool Has(TestBattle battle, int x, int y, GroundState state) =>
        battle.State.Ground.Has(new GridPos(x, y), state);

    // ---- Reagents (Rulebook §8.5)

    [Theory]
    [InlineData(15, 5 + 3)]       // Hit: 3 + 2 Might, + 3 Vulnerability
    [InlineData(10, 3 + 3)]       // Graze: (3 + 2) / 2 → 3, then + 3
    public void AcidFlask_OnAChemicalVulnerableFoe_DealsThreeMore(int d20, int dealt)
    {
        var golem = TestContent.Dummy(hp: 30) with
        {
            Resistances = new Dictionary<DamageType, int> { [DamageType.Physical] = 3, [DamageType.Chemical] = -3 },
        };
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, d20, 3), Caster(AcidFlask), ('c', golem, E));

        var result = battle.Use('A', AcidFlask, 'c');

        Assert.Contains(result.Events, e => e is DamageDealt { Type: DamageType.Chemical, Adjusted: 3 } d && d.Amount == dealt);
        Assert.Equal(30 - dealt, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void AcidFlask_SpendsAVitriolAndMana_Deals1d6PlusMightChemical_AndCorrodes()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 3), Caster(AcidFlask), Foe('c'));

        var result = battle.Use('A', AcidFlask, 'c');

        Assert.True(result.IsAccepted);
        Assert.Equal(25, battle.UnitOf('c').Hp);
        Assert.Contains(result.Events, e => e is DamageDealt { Amount: 5, Type: DamageType.Chemical });
        Assert.True(battle.UnitOf('c').HasCondition("corroded"));
        Assert.Equal(10, battle.UnitOf('c').CurrentDefense()); // Corroded: −2 Defense
        Assert.Equal(1, Count(battle, 'A', Vitriol));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
        Assert.Contains(result.Events, e => e is ReagentSpent { ItemId: "vitriol", Count: 1, Remaining: 1 });
    }

    [Fact]
    public void AReagentCost_NeedsTheReagentInTheCastersOwnBag()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1),
            ('A', Chemist(AcidFlask) with { Items = [] }, P), Foe('c'));

        var result = battle.Engine.Validate(new UseAbilityCommand(Id('A'), AcidFlask.Id, battle.UnitOf('c').Position));

        Assert.Equal(ValidationReason.NotEnoughReagents, result.Reason);
    }

    [Fact]
    public void AcidFlask_Graze_HalvesTheDamage_AndGivesNoCorroded_ButSpendsTheVitriol()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 9, 3), Caster(AcidFlask), Foe('c'));

        battle.Use('A', AcidFlask, 'c');

        Assert.Equal(27, battle.UnitOf('c').Hp); // 5 halved, rounded up
        Assert.False(battle.UnitOf('c').HasCondition("corroded"));
        Assert.Equal(1, Count(battle, 'A', Vitriol));
    }

    [Fact]
    public void AcidFlask_OnAnObject_HitsWithoutARoll_ForDoubleDamage()
    {
        var pillar = TestContent.StonePillar with { Tokens = 1 };
        var battle = Started(["A....", ".....", "....c"], new FixedDiceRoller(20, 1, 3),
            Caster(pillar, AcidFlask with { Tokens = 1 }), Foe('c'));
        battle.Use('A', pillar, new GridPos(3, 0));

        var result = battle.Use('A', AcidFlask with { Tokens = 1 }, new GridPos(3, 0));

        Assert.True(result.IsAccepted);
        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Equal(2, battle.State.UnitAt(new GridPos(3, 0))!.Hp); // 12 − 2 × (3 + 2)
        Assert.False(battle.State.UnitAt(new GridPos(3, 0))!.HasCondition("corroded")); // objects hold no conditions
    }

    [Fact]
    public void Dissolve_NeedsACorrodedEnemy_Deals3d6PlusMight_AndEndsCorroded()
    {
        var corrode = Mark("corroded");
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 15, 1, 2, 3), Caster(corrode, Dissolve), Foe('c'));
        Assert.Equal(
            ValidationReason.TargetLacksCondition,
            battle.Engine.Validate(new UseAbilityCommand(Id('A'), Dissolve.Id, battle.UnitOf('c').Position)).Reason);
        battle.Use('A', corrode, 'c');

        var result = battle.Use('A', Dissolve, 'c');

        Assert.True(result.IsAccepted);
        Assert.Equal(22, battle.UnitOf('c').Hp); // 1 + 2 + 3 + Might 2
        Assert.False(battle.UnitOf('c').HasCondition("corroded"));
    }

    // ---- Venom Coating and Poisoned (Rulebook §7)

    [Fact]
    public void VenomCoating_TheNextBasicAttackPoisonsOnAHit_AndPoisonedDeals1d4ChemicalAtTurnStart()
    {
        var battle = Started(["Abc"], new FixedDiceRoller(20, 10, 5, 15, 3, 2), Caster(VenomCoating), Friend('b'), Foe('c'));
        battle.Use('A', VenomCoating, 'b');
        Assert.True(battle.UnitOf('b').HasCondition("venom_coating"));
        battle.EndTurn('A');

        battle.Use('b', TestContent.Strike, 'c'); // d20 15 hits: 3 + 2

        Assert.False(battle.UnitOf('b').HasCondition("venom_coating"));
        Assert.True(battle.UnitOf('c').HasCondition("poisoned"));
        var turn = battle.EndTurn('b'); // c's turn starts: Poisoned 1d4 = 2, no Might
        Assert.Contains(turn.Events, e => e is DamageDealt { Amount: 2, Type: DamageType.Chemical });
        Assert.Equal(23, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void VenomCoating_IsUsedUpOnAMiss_WithoutPoisoning()
    {
        var battle = Started(["Abc"], new FixedDiceRoller(20, 10, 5, 1), Caster(VenomCoating), Friend('b'), Foe('c'));
        battle.Use('A', VenomCoating, 'b');
        battle.EndTurn('A');

        battle.Use('b', TestContent.Strike, 'c');

        Assert.False(battle.UnitOf('b').HasCondition("venom_coating"));
        Assert.False(battle.UnitOf('c').HasCondition("poisoned"));
    }

    // ---- Quicklime

    [Fact]
    public void Quicklime_AgainstAWetTarget_AddsFireWithoutMightAndHeat_RemovesWet_AndDriesItsCellWithoutSteam()
    {
        // c steps onto the water (Wet), then A throws the lime
        var battle = Started(["A..,c"], new FixedDiceRoller(20, 1, 15, 3, 4), Caster(Quicklime), Foe('c'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(3, 0));
        Assert.True(battle.UnitOf('c').HasCondition("wet"));
        battle.EndTurn('c');

        var result = battle.Use('A', Quicklime, 'c');

        Assert.True(result.IsAccepted);
        Assert.Equal(21, battle.UnitOf('c').Hp); // 3 + 2 Chemical, 4 Fire
        Assert.Contains(result.Events, e => e is DamageDealt { Amount: 4, Type: DamageType.Fire });
        Assert.False(battle.UnitOf('c').HasCondition("wet"));
        Assert.Equal(2, battle.UnitOf('c').Thermal.Value);
        Assert.False(battle.State.IsWet(new GridPos(3, 0)));
        Assert.Empty(battle.State.AreaEffects.CellsWith(AreaEffect.Steam));
    }

    [Fact]
    public void Quicklime_AgainstADryTarget_IsOnlyItsChemicalDamage()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 3), Caster(Quicklime), Foe('c'));

        battle.Use('A', Quicklime, 'c');

        Assert.Equal(25, battle.UnitOf('c').Hp);
        Assert.Equal(0, battle.UnitOf('c').Thermal.Value);
    }

    [Fact]
    public void Quicklime_AimedAtAWetCell_DriesItWithoutARollOrSteam()
    {
        var battle = Started(["A..,", "z..."], new FixedDiceRoller(20, 1), Caster(Quicklime), Foe('z'));

        var result = battle.Use('A', Quicklime, new GridPos(3, 0));

        Assert.True(result.IsAccepted);
        Assert.False(battle.State.IsWet(new GridPos(3, 0)));
        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Contains(result.Events, e => e is GroundChanged { State: GroundState.Water, Cause: GroundChangeCause.Dried });
        Assert.Empty(battle.State.AreaEffects.CellsWith(AreaEffect.Steam));
        Assert.Equal(1, Count(battle, 'A', Lime));
    }

    [Fact]
    public void Quicklime_NeedsAnEnemyOrAWetCell()
    {
        var battle = Started(["A...", "z..."], new FixedDiceRoller(20, 1), Caster(Quicklime), Foe('z'));

        var result = battle.Engine.Validate(new UseAbilityCommand(Id('A'), Quicklime.Id, new GridPos(3, 0)));

        Assert.Equal(ValidationReason.InvalidTarget, result.Reason);
    }

    // ---- Oil Slick and Smoke Pot

    [Fact]
    public void OilSlick_OilsTheSquare_AndOilOnAFireCatchesAtOnce_SpreadingThroughConnectedOil()
    {
        // the square toward A from (3,2): (2,1) (3,1) (2,2) (3,2); (2,1) burns; (4,1) is oil beside it
        var battle = Started(["A....", "..*.&", "z...."], new FixedDiceRoller(20, 1), Caster(OilSlick), Foe('z'));

        var result = battle.Use('A', OilSlick, new GridPos(3, 2));

        Assert.True(result.IsAccepted);
        Assert.Contains(result.Events, e => e is GroundChanged { State: GroundState.Oil, Cause: GroundChangeCause.Oiled });
        foreach (var (x, y) in new[] { (2, 1), (3, 1), (2, 2), (3, 2), (4, 1) })
        {
            Assert.True(Has(battle, x, y, GroundState.Burning), $"({x},{y}) burns");
            Assert.False(Has(battle, x, y, GroundState.Oil), $"({x},{y}) has no oil left");
        }
    }

    [Fact]
    public void OilSlick_OnPlainGround_LeavesOil()
    {
        var battle = Started(["A....", ".....", "z...."], new FixedDiceRoller(20, 1), Caster(OilSlick), Foe('z'));

        battle.Use('A', OilSlick, new GridPos(3, 2));

        Assert.Equal(4, battle.State.Ground.CellsWith(GroundState.Oil).Count);
        Assert.Equal(1, Count(battle, 'A', Naphtha));
    }

    [Fact]
    public void SmokePot_FillsTheCellAndItsNeighboursWithSmoke_SpendingNaphthaAndLime()
    {
        var battle = Started(["A.....", "......", "z....."], new FixedDiceRoller(20, 1), Caster(SmokePot), Foe('z'));

        var result = battle.Use('A', SmokePot, new GridPos(4, 1));

        Assert.True(result.IsAccepted);
        Assert.Equal(9, battle.State.AreaEffects.CellsWith(AreaEffect.Smoke).Count);
        Assert.Equal(1, Count(battle, 'A', Naphtha));
        Assert.Equal(1, Count(battle, 'A', Lime));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    // ---- Tincture and Purge

    [Fact]
    public void Tincture_HealsAnAlly1d4PlusMight_AndEndsPoisoned()
    {
        var poison = Mark("poisoned");
        var battle = Started(["Ab", "..", "z."], new FixedDiceRoller(20, 1, 1, 1, 1, 2), Caster(Hurt, poison, Tincture), Friend('b'), Foe('z'));
        battle.Use('A', Hurt, 'b');
        battle.Use('A', Hurt, 'b');
        battle.Use('A', poison, 'b');

        var result = battle.Use('A', Tincture, 'b');

        Assert.True(result.IsAccepted);
        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Equal(28, battle.UnitOf('b').Hp); // 24 + 2 + Might 2
        Assert.False(battle.UnitOf('b').HasCondition("poisoned"));
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Purge_EndsPoisonedCorrodedWetAndCharged()
    {
        var mark = Mark("poisoned", "corroded", "wet", "charged");
        var battle = Started(["Ab", "..", "z."], new FixedDiceRoller(20, 1, 1), Caster(mark, Purge), Friend('b'), Foe('z'));
        battle.Use('A', mark, 'b');

        battle.Use('A', Purge, 'b');

        var b = battle.UnitOf('b');
        Assert.False(b.HasCondition("poisoned") || b.HasCondition("corroded") || b.HasCondition("wet")
            || b.HasCondition("charged"));
        Assert.Equal(1, Count(battle, 'A', Lime));
    }

    // ---- Refine

    [Fact]
    public void Refine_HarvestsTwoRubbleWithinOne_AndGainsTwoRandomReagents()
    {
        var battle = Started(["%A%", "...", "z.."], new FixedDiceRoller(20, 1, 1, 4), Caster(Refine), Foe('z'));

        var result = battle.Use('A', Refine, 'A');

        Assert.True(result.IsAccepted);
        Assert.Empty(battle.State.Ground.CellsWith(GroundState.Rubble));
        Assert.Contains(result.Events, e => e is GroundChanged { State: GroundState.Rubble, Cause: GroundChangeCause.Refined });
        Assert.Equal(3, Count(battle, 'A', Vitriol)); // 1d4 = 1
        Assert.Equal(3, Count(battle, 'A', Salts)); // 1d4 = 4
        Assert.Equal(2, result.Events.OfType<ReagentGained>().Count());
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Refine_TakesThePickedRubble_AndNeedsTwo()
    {
        var battle = Started(["%A%", "..%", "z.."], new FixedDiceRoller(20, 1, 2, 3), Caster(Refine), Foe('z'));

        var result = battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), Refine.Id, new GridPos(1, 0), Chosen: [new GridPos(2, 1), new GridPos(2, 0)]));

        Assert.True(result.IsAccepted);
        Assert.True(Has(battle, 0, 0, GroundState.Rubble));
        Assert.False(Has(battle, 2, 1, GroundState.Rubble));
        var lean = Started(["%A.", "z.."], new FixedDiceRoller(20, 1), Caster(Refine), Foe('z'));
        Assert.Equal(
            ValidationReason.NotEnoughRubble,
            lean.Engine.Validate(new UseAbilityCommand(Id('A'), Refine.Id, new GridPos(1, 0))).Reason);
    }

    // ---- Neutralize

    [Fact]
    public void Neutralize_PreventsCorroded_ButTheDamageStillApplies()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 3), Caster(AcidFlask), ('c', Chemist(Neutralize), E));

        var result = battle.Use('A', AcidFlask, 'c');

        Assert.Contains(result.Events, e => e is ReactionUsed { Trigger: ReactionTrigger.Condition });
        Assert.False(battle.UnitOf('c').HasCondition("corroded"));
        Assert.Equal(15, battle.UnitOf('c').Hp); // 20 − 5
        Assert.Equal(1, Count(battle, 'c', Lime));
        Assert.Equal(9, battle.UnitOf('c').Mana.Value);
    }

    [Fact]
    public void Neutralize_ProtectsAnAllyWithinThree_FromVenomCoatingsPoison()
    {
        var battle = Started(["Abc.d"], new FixedDiceRoller(20, 10, 5, 1, 15, 3),
            Caster(VenomCoating), Friend('b'), Foe('c'), ('d', Chemist(Neutralize), E));
        battle.Use('A', VenomCoating, 'b');
        battle.EndTurn('A');

        var result = battle.Use('b', TestContent.Strike, 'c');

        Assert.Contains(result.Events, e => e is ReactionUsed { Trigger: ReactionTrigger.Condition });
        Assert.False(battle.UnitOf('c').HasCondition("poisoned"));
        Assert.Equal(25, battle.UnitOf('c').Hp);
        Assert.False(battle.UnitOf('d').HasReaction);
    }
}
