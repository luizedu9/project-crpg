using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Draw Water (Rulebook §13): the clicked dry cell receives the water the cost took; with 2, the second goes on a picked
/// dry neighbour (<see cref="MaxCells"/>).
/// </summary>
[GlobalClass]
public partial class DrawWaterEffectResource : SpellEffectResource
{
    /// <summary>Most dry cells next to the target the caster may pick for the extra water (1).</summary>
    [Export] public int MaxCells { get; set; } = 1;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => MaxCells >= 0
        ? new DrawWaterEffect(MaxCells)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has a negative MaxCells.");
}
