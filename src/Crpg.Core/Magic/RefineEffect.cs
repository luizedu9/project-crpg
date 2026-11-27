using Crpg.Core.Items;

namespace Crpg.Core.Magic;

/// <summary>
/// Refine (Rulebook §17): after its cost harvested the rubble, the caster gains <paramref name="Count"/> random Reagents,
/// each rolled on <c>1d</c>(table size) from <paramref name="Table"/> (Vitriol, Naphtha, Lime, Salts), into its own bag
/// (<c>ReagentGained</c>). No roll against anyone.
/// </summary>
public sealed record RefineEffect(IReadOnlyList<ItemDefinition> Table, int Count = 2) : SpellEffect;
