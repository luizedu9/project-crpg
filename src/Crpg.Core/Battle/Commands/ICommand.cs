using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>A request to change battle state; validated, then executed by <c>BattleEngine</c> (spec §6.3).</summary>
public interface ICommand
{
    /// <summary>The unit acting.</summary>
    UnitId Unit { get; }
}
