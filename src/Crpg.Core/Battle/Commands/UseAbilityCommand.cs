using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>Use <paramref name="Ability"/> on the <paramref name="Target"/> cell, spending its cost (§3.5, §3.7).</summary>
public sealed record UseAbilityCommand(UnitId Unit, AbilityId Ability, GridPos Target) : ICommand;
