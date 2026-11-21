using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>A spell's energy cost (MAGIC_SPEC §4). The Action is always paid in addition and is not part of it.</summary>
public abstract record EnergyCost
{
    /// <summary>What paying this cost would change on <paramref name="caster"/> now, or why it can't.</summary>
    public abstract CostPlan Plan(Unit caster);
}
