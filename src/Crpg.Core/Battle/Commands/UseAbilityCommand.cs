using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// Use <paramref name="Ability"/> on the <paramref name="Target"/> cell, spending its cost (§3.5, §3.7).
/// <paramref name="SecondTarget"/> is the second unit's cell for a spell that takes two (Arc, Lodestone; MAGIC_SPEC
/// §7.27); null otherwise.
/// </summary>
public sealed record UseAbilityCommand(UnitId Unit, AbilityId Ability, GridPos Target, GridPos? SecondTarget = null)
    : ICommand;
