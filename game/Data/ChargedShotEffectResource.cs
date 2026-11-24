using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Charged Shot effect content (MAGIC_SPEC §7.25): the condition a hit gives the shot's target.</summary>
[GlobalClass]
public partial class ChargedShotEffectResource : SpellEffectResource
{
    /// <summary>Condition id given on a hit (<c>charged</c>).</summary>
    [Export] public string ConditionId { get; set; } = "charged";

    /// <inheritdoc />
    public override SpellEffect ToEffect() => ConditionId.Length > 0
        ? new ChargedShotEffect(ConditionId)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has no ConditionId.");
}
