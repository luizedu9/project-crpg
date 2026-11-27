using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Condense (Rulebook §13): the clicked dry cell and up to <see cref="MaxCells"/> picked dry neighbours become wet.</summary>
[GlobalClass]
public partial class CondenseEffectResource : SpellEffectResource
{
    /// <summary>Most extra dry cells next to the target the caster may pick (2).</summary>
    [Export] public int MaxCells { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => MaxCells >= 0
        ? new CondenseEffect(MaxCells)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has a negative MaxCells.");
}
