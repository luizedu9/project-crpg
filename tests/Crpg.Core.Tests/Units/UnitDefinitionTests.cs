using Crpg.Core.Abilities;
using Crpg.Core.Dice;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.Units;

/// <summary>Unit content, inventory and turn resources (spec §3.2, §3.9, §3.12).</summary>
public sealed class UnitDefinitionTests
{
    [Fact]
    public void AllAbilities_ComeFromEveryCarriedWeaponThenInnate()
    {
        var bite = TestContent.Melee("bite", "1d6") with { Source = AbilitySource.Innate };
        var fighter = TestContent.Fighter with { InnateAbilities = [bite] };

        Assert.Equal(new[] { "slash", "pierce", "throw", "bite" }, fighter.AllAbilities.Select(a => a.Id.Value));
    }

    [Fact]
    public void StartingWeapon_DefaultsToFirst_OrTheNamedOne()
    {
        Assert.Equal("longsword", TestContent.Fighter.StartingWeapon?.Id);
        Assert.Equal("lance", (TestContent.Fighter with { Equipment = TestContent.InHand("lance") }).StartingWeapon?.Id);
        Assert.Null(TestContent.Dummy().StartingWeapon);
    }

    [Fact]
    public void Unit_UsesOnlyTheEquippedWeaponsAbilities_PlusInnate()
    {
        var bite = TestContent.Melee("bite", "1d6") with { Source = AbilitySource.Innate };
        var battle = TestBattle.Create(["Fc"], new FixedDiceRoller(),
            ('F', TestContent.Fighter with { InnateAbilities = [bite] }, Faction.Player),
            ('c', TestContent.Dummy(), Faction.Enemy));
        var fighter = battle.UnitOf('F');

        Assert.Equal("longsword", fighter.EquippedWeapon?.Id);
        Assert.Equal(new[] { "longsword", "lance" }, fighter.Inventory.Weapons.Select(w => w.Id));
        Assert.Equal(new[] { "slash", "bite" }, fighter.Abilities.Select(a => a.Id.Value));
        Assert.Null(fighter.FindAbility(new AbilityId("throw")));
    }

    [Fact]
    public void InnateOnlyUnit_IsUnarmed_AndHasItsInnateAbilities()
    {
        var dummy = TestContent.Dummy(abilities: TestContent.Strike);

        Assert.Empty(dummy.Weapons);
        Assert.Equal(new AbilityId("strike"), Assert.Single(dummy.AllAbilities).Id);
    }

    [Fact]
    public void TurnResources_AtTurnStart_AreFullWithParityZero()
    {
        Assert.Equal(new TurnResources(6, 1, 0, 1), TurnResources.ForTurnStart(speed: 6, actions: 1, bonusActions: 1));
    }
}
