using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Cryo Snap effect content (Rulebook §12): a chilling effect on the attacker and Heat for the caster.</summary>
[GlobalClass]
public partial class CryoSnapEffectResource : SpellEffectResource
{
    /// <summary>Heat the caster gains (2).</summary>
    [Export] public int Heat { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Heat >= 0
        ? new CryoSnapEffect(Heat)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs a Heat of 0 or more.");
}
