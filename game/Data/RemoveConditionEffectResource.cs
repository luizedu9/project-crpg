using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Remove-condition effect content (Detonate, Shatter): the condition id ended on the target.</summary>
[GlobalClass]
public partial class RemoveConditionEffectResource : SpellEffectResource
{
    /// <summary>Condition id (<c>overheated</c>, <c>frostbite</c>).</summary>
    [Export] public string ConditionId { get; set; } = "overheated";

    /// <inheritdoc />
    public override SpellEffect ToEffect() => ConditionId.Length > 0
        ? new RemoveConditionEffect(ConditionId)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has no ConditionId.");
}
