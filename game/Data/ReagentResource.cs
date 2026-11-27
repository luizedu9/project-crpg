using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Reagent content edited as <c>content/reagents/*.tres</c> (Rulebook §8.5): carried in the bag, stacks, spent by
/// Chemistry spells (<see cref="SpellResource.CostReagents"/>) and gained by Refine. It can't be used on its own.
/// </summary>
[GlobalClass]
public partial class ReagentResource : ItemResource
{
}
