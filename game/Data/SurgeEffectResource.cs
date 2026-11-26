using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Surge effect content (Rulebook §10): movement points the caster gains this turn.</summary>
[GlobalClass]
public partial class SurgeEffectResource : SpellEffectResource
{
    /// <summary>Extra movement points (2); steps paid with them give no kinetic.</summary>
    [Export] public int MovePoints { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => MovePoints > 0
        ? new SurgeEffect(MovePoints)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs positive MovePoints.");
}
