using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Static Bolt effect content (Rulebook §14): the condition a hit gives the shot's target.</summary>
[GlobalClass]
public partial class StaticBoltEffectResource : SpellEffectResource
{
    /// <summary>Condition id given on a hit (<c>charged</c>).</summary>
    [Export] public string ConditionId { get; set; } = "charged";

    /// <inheritdoc />
    public override SpellEffect ToEffect() => ConditionId.Length > 0
        ? new StaticBoltEffect(ConditionId)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has no ConditionId.");
}
