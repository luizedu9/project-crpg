using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;
using Crpg.Core.Dice;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>The unarmed Strike of an empty-handed unit (Rulebook §8.1, §8.2) and Stride from Finesse (Rulebook §3.2).</summary>
public sealed class UnarmedStrikeTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    [Fact]
    public void AUnitWithNoWeapon_StrikesUnarmed_ForOneToken_1d4PlusMight_AndGainsMeleeKinetic()
    {
        // initiative A 20, c 1; Strike: d20 15 hits Defense 12, d4 3 + Might 2 = 5
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 15, 3),
            ('A', TestContent.Arcwright(), P), ('c', TestContent.Dummy(hp: 30), E));
        var strike = battle.State.Rules.UnarmedStrike;
        Assert.Contains(strike, battle.UnitOf('A').Abilities);

        var result = battle.Use('A', strike, 'c');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Contains(new DamageDealt(Id('c'), 5, DamageType.Physical, 25), result.Events);
        Assert.Equal(2, battle.UnitOf('A').Resources.Tokens);
        Assert.Equal(4, battle.UnitOf('A').Kinetic.Value); // a melee or unarmed Hit: +4 (Rulebook §8.2)
        Assert.Equal(2, battle.UnitOf('A').TokenCost(strike)); // the turn's second attack: ◆ ◆
    }

    [Fact]
    public void AUnitHoldingAWeapon_HasNoStrike_OnlyTheWeaponsAbilities()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Kineticist(), P), ('c', TestContent.Dummy(), E));

        var abilities = battle.UnitOf('A').Abilities;

        Assert.Equal(TestContent.Longsword.Abilities[0], abilities[0]);
        Assert.DoesNotContain(battle.State.Rules.UnarmedStrike, abilities);
        Assert.Equal(ValidationReason.UnknownAbility, battle.Use('A', battle.State.Rules.UnarmedStrike, 'c').Reason);
    }

    [Fact]
    public void AUnitHoldingABow_HasNoStrike_SoItMakesNoOpportunityAttack()
    {
        var battle = Started(["c...", "A..."], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(abilities: TestContent.Bow), P), ('c', TestContent.AshKinSkirmisher, E));

        Assert.DoesNotContain(battle.State.Rules.UnarmedStrike, battle.UnitOf('c').Abilities);
        Assert.Empty(battle.Engine.PreviewMove(Id('A'), new GridPos(3, 1)));
    }

    [Fact]
    public void AUnitThatNeverActs_HasNoStrike_SoItMakesNoOpportunityAttack()
    {
        var construct = TestContent.Dummy(abilities: TestContent.Bow) with { InnateAbilities = [], NeverActs = true };
        var battle = Started(["c...", "A..."], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(abilities: TestContent.Bow), P), ('c', construct, E));

        Assert.Empty(battle.UnitOf('c').Abilities);
        Assert.Empty(battle.Engine.PreviewMove(Id('A'), new GridPos(3, 1)));
    }

    [Fact]
    public void Stride_IsBasePlusFinesse()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(stride: 4, finesse: 3), P), ('c', TestContent.Dummy(), E));

        Assert.Equal(7, battle.UnitOf('A').Stride);
        Assert.Equal(7, battle.UnitOf('A').StridePerToken);
    }
}
