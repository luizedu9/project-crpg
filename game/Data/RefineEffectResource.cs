using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Refine (Rulebook §17): the caster gains <see cref="Count"/> random Reagents, each rolled on <c>1d</c>(table size) from
/// <see cref="Table"/> in order (1 Vitriol, 2 Naphtha, 3 Lime, 4 Salts).
/// </summary>
[GlobalClass]
public partial class RefineEffectResource : SpellEffectResource
{
    /// <summary>The Reagents the die picks from, in die order.</summary>
    [Export] public Godot.Collections.Array<ReagentResource> Table { get; set; } = [];

    /// <summary>How many random Reagents a cast gives (2).</summary>
    [Export] public int Count { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Count > 0 && Table.Count > 0 && Table.All(r => r is not null)
        ? new RefineEffect(Table.Select(r => ContentMapper.ToItem(r)).ToList(), Count)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs a Reagent table and a count.");
}
