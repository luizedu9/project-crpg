using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Remove-condition effect content (Detonate, Shatter): the condition id ended on the target on a Hit, and with
/// <see cref="OnGraze"/> on a Graze too.
/// </summary>
[GlobalClass]
public partial class RemoveConditionEffectResource : SpellEffectResource
{
    /// <summary>Condition id (<c>overheated</c>, <c>frostbite</c>).</summary>
    [Export] public string ConditionId { get; set; } = "overheated";

    /// <summary>Whether a Graze ends it too (Detonate, Shatter).</summary>
    [Export] public bool OnGraze { get; set; }

    /// <inheritdoc />
    public override SpellEffect ToEffect() => ConditionId.Length > 0
        ? new RemoveConditionEffect(ConditionId, OnGraze)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has no ConditionId.");
}
