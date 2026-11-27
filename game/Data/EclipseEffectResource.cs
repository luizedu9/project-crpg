using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Eclipse effect content (Rulebook §15): ends the listed conditions and the fires in the area; the caster gains
/// <see cref="CasterCondition"/> if it absorbed any.
/// </summary>
[GlobalClass]
public partial class EclipseEffectResource : SpellEffectResource
{
    /// <summary>Condition ids ended in the area (<c>dazzled</c>, <c>luminous_aura</c>).</summary>
    [Export] public string[] Conditions { get; set; } = ["dazzled", "luminous_aura"];

    /// <summary>What the caster gains when anything was absorbed (<c>charged</c>).</summary>
    [Export] public string CasterCondition { get; set; } = "charged";

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Conditions.Length > 0 && CasterCondition.Length > 0
        ? new EclipseEffect(Conditions, CasterCondition)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs Conditions and a CasterCondition.");
}
