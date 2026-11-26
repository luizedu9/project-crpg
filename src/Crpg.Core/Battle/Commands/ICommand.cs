using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>A request to change battle state; validated, then executed by <c>BattleEngine</c> (PROJECT_SPEC §3.3).</summary>
public interface ICommand
{
    /// <summary>The unit acting.</summary>
    UnitId Unit { get; }
}
