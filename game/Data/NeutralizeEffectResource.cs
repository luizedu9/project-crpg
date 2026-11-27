using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Neutralize (Rulebook §17, reaction): one of <see cref="Conditions"/> about to be given to you or an ally in range is
/// prevented; the damage still applies.
/// </summary>
[GlobalClass]
public partial class NeutralizeEffectResource : SpellEffectResource
{
    /// <summary>The condition ids it prevents (<c>corroded</c>, <c>poisoned</c>).</summary>
    [Export] public string[] Conditions { get; set; } = ["corroded", "poisoned"];

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Conditions.Length > 0 && Conditions.All(c => c.Length > 0)
        ? new NeutralizeEffect(Conditions)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs condition ids.");
}
