using Crpg.Core.Abilities;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.Units;

/// <summary>Unit content and turn resources (spec §3.2, §3.9).</summary>
public sealed class UnitDefinitionTests
{
    [Fact]
    public void Abilities_ComeFromWeaponsThenInnate()
    {
        var bite = TestContent.Melee("bite", 3, "1d6");
        var wolf = TestContent.Fighter with { InnateAbilities = [bite] };

        var ids = wolf.Abilities.Select(a => a.Id.Value);

        Assert.Equal(new[] { "slash", "throw", "bite" }, ids);
    }

    [Fact]
    public void InnateOnlyUnit_HasAbilitiesWithoutWeapons()
    {
        var dummy = TestContent.Dummy(abilities: TestContent.Strike);

        Assert.Empty(dummy.Weapons);
        Assert.Equal(new AbilityId("strike"), Assert.Single(dummy.Abilities).Id);
    }

    [Fact]
    public void TurnResources_AtTurnStart_AreFullWithParityZero()
    {
        var resources = TurnResources.ForTurnStart(speed: 6, actions: 1);

        Assert.Equal(new TurnResources(6, 1, 0), resources);
    }
}
