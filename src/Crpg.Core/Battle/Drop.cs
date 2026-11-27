using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// One stack a defeated unit dropped (Rulebook §8.6): it lies on <paramref name="Cell"/> until a hero collects it after
/// the fight. <paramref name="Id"/> is unique in the battle; <paramref name="From"/> is the unit that carried it.
/// </summary>
public sealed record Drop(int Id, GridPos Cell, UnitId From, ItemStack Stack);
