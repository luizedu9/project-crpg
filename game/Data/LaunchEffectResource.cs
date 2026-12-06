using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Launch effect content (Rulebook §10): how far the ally flies, and the condition it lands with beside an enemy.</summary>
[GlobalClass]
public partial class LaunchEffectResource : SpellEffectResource
{
    /// <summary>Most cells thrown in a straight line (5).</summary>
    [Export] public int Cells { get; set; } = 5;

    /// <summary>The condition it gains landing adjacent to an enemy (<c>launched</c>: next melee attack +1d6).</summary>
    [Export] public string ConditionId { get; set; } = "launched";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Cells > 0 && ConditionId.Length > 0
            ? new LaunchEffect(Cells, ConditionId)
            : throw new InvalidOperationException($"Content error: {ResourcePath} needs positive Cells and a ConditionId.");
}
