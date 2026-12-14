using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// Use <paramref name="Ability"/> on the <paramref name="Target"/> cell, spending its cost (PROJECT_SPEC §4.2, Rulebook §2.2).
/// <paramref name="SecondTarget"/> is the second unit's cell for a spell that takes two (Forked Spark, Orbit Lock;
/// Rulebook §14); null otherwise. <paramref name="Chosen"/> are the cells the caster picks inside the area (Flashpoint's
/// wet cells to boil, Rulebook §12); null or empty = none. <paramref name="Option"/> is the named choice a spell offers at
/// its target (<c>Magic.SpellOptions</c>: Transmute's conversion, Transpose's field; Rulebook §17); null = the first.
/// </summary>
public sealed record UseAbilityCommand(
    UnitId Unit,
    AbilityId Ability,
    GridPos Target,
    GridPos? SecondTarget = null,
    IReadOnlyList<GridPos>? Chosen = null,
    string? Option = null)
    : ICommand;
