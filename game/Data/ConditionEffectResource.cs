using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Condition effect content (Arrest, MAGIC_SPEC §7.12): the id of a condition in the rules' catalog.</summary>
[GlobalClass]
public partial class ConditionEffectResource : SpellEffectResource
{
    /// <summary>Condition id (<c>arrested</c>); Core's setup knows the catalog.</summary>
    [Export] public string ConditionId { get; set; } = "arrested";

    /// <inheritdoc />
    public override SpellEffect ToEffect() => ConditionId.Length > 0
        ? new ApplyConditionEffect(ConditionId)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has no ConditionId.");
}
