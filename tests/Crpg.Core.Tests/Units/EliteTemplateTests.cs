using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Items;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Units;

/// <summary>The Elite template (Rulebook §19).</summary>
public sealed class EliteTemplateTests
{
    private static readonly ConsumableDefinition StandardSalve =
        new("vitality_salve_standard", "Standard Vitality Salve", [new HealEffect(DiceExpression.Parse("2d4"))]);

    private static int TotalHp(UnitDefinition unit) =>
        unit.MaxHp + (unit.Attributes.Resilience * AttributeRules.Default.HpPerResilience);

    [Theory]
    [InlineData(6, 2, 30)] // Ash-Kin Marauder: 12 → 30
    [InlineData(2, 3, 28)] // Crag Hound: 11 → 27.5, rounded up
    [InlineData(2, 2, 20)] // Ash-Kin Skirmisher: 8 → 20
    [InlineData(4, 1, 18)] // a caster: 7 → 17.5, rounded up
    public void TotalHp_TimesTwoAndAHalf_RoundedUp_ResilienceUnchanged(int baseHp, int resilience, int eliteHp)
    {
        var creature = TestContent.AshKinMarauder with { MaxHp = baseHp, Attributes = new Attributes(2, 2, 0, resilience) };

        var elite = EliteTemplate.Apply(creature, StandardSalve);

        Assert.Equal(eliteHp, TotalHp(elite));
        Assert.Equal(resilience, elite.Attributes.Resilience);
    }

    [Fact]
    public void Defense_PlusOne_ANameAndId_AndAnExtraStandardSalve()
    {
        var elite = EliteTemplate.Apply(TestContent.AshKinMarauder, StandardSalve);

        Assert.Equal(TestContent.AshKinMarauder.Defense + 1, elite.Defense);
        Assert.Equal("Elite ash_kin_marauder", elite.Name);
        Assert.Equal("ash_kin_marauder_elite", elite.Id);
        Assert.Equal(1, elite.FlatDamageBonus);
        Assert.Equal(
            new[] { "scimitar", "javelin", "vitality_salve_standard" }, elite.Items.Select(s => s.Id));
    }

    [Fact]
    public void ItsDamageRolls_AddOne_OnTopOfMight()
    {
        // initiative g 20, c 1; Slash: d20 15 hits Defense 12, d6 3 + Might 2 + Elite 1 = 6
        var battle = Started(["gc"], new FixedDiceRoller(20, 1, 15, 3),
            ('g', EliteTemplate.Apply(TestContent.AshKinMarauder, StandardSalve), Faction.Enemy),
            ('c', TestContent.Dummy(hp: 30), Faction.Player));

        var result = battle.Use('g', TestContent.Scimitar.Abilities[0], 'c');

        Assert.Contains(new DamageDealt(Id('c'), 6, DamageType.Physical, 24), result.Events);
    }
}
