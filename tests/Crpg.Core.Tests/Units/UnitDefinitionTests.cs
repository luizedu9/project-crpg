using Crpg.Core.Abilities;
using Crpg.Core.Dice;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.Units;

/// <summary>Unit content, inventory and turn resources (Rulebook §3, §5, §8).</summary>
public sealed class UnitDefinitionTests
{
    [Fact]
    public void AllAbilities_ComeFromEveryCarriedWeaponThenInnate()
    {
        var bite = TestContent.Melee("bite", "1d6") with { Source = AbilitySource.Innate };
        var vanguard = TestContent.Vanguard with { InnateAbilities = [bite] };

        Assert.Equal(new[] { "slash", "thrust", "hurl", "bite" }, vanguard.AllAbilities.Select(a => a.Id.Value));
    }

    [Fact]
    public void StartingWeapon_DefaultsToFirst_OrTheNamedOne()
    {
        Assert.Equal("longsword", TestContent.Vanguard.StartingWeapon?.Id);
        Assert.Equal("javelin", (TestContent.Vanguard with { Equipment = TestContent.InHand("javelin") }).StartingWeapon?.Id);
        Assert.Null(TestContent.Dummy().StartingWeapon);
    }

    [Fact]
    public void Unit_UsesOnlyTheEquippedWeaponsAbilities_PlusInnate()
    {
        var bite = TestContent.Melee("bite", "1d6") with { Source = AbilitySource.Innate };
        var battle = TestBattle.Create(["Fc"], new FixedDiceRoller(),
            ('F', TestContent.Vanguard with { InnateAbilities = [bite] }, Faction.Player),
            ('c', TestContent.Dummy(), Faction.Enemy));
        var vanguard = battle.UnitOf('F');

        Assert.Equal("longsword", vanguard.EquippedWeapon?.Id);
        Assert.Equal(new[] { "longsword", "javelin" }, vanguard.Inventory.Weapons.Select(w => w.Id));
        Assert.Equal(new[] { "slash", "bite" }, vanguard.Abilities.Where(a => !a.IsAid).Select(a => a.Id.Value)); // no Strike with a weapon (Rulebook §8.1)
        Assert.Null(vanguard.FindAbility(new AbilityId("hurl")));
    }

    [Fact]
    public void InnateOnlyUnit_IsUnarmed_AndHasItsInnateAbilities()
    {
        var dummy = TestContent.Dummy(abilities: TestContent.Strike);

        Assert.Empty(dummy.Weapons);
        Assert.Equal(new AbilityId("strike"), Assert.Single(dummy.AllAbilities).Id);
    }

    [Fact]
    public void TurnResources_AtTurnStart_HaveAllTokens_NoStride_ParityZero()
    {
        Assert.Equal(new TurnResources(0, 3, 0) { TurnTokens = 3 }, TurnResources.ForTurnStart(tokens: 3));
    }
}
