using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Equivalence (Rulebook §17, reaction): an enemy's condition, heating or chilling goes back to it, with half the
/// damage, for the reactor and its allies within <see cref="Reach"/>.
/// </summary>
[GlobalClass]
public partial class EquivalenceEffectResource : SpellEffectResource
{
    /// <summary>How far from the reactor its allies are covered.</summary>
    [Export] public int Reach { get; set; } = 3;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => new EquivalenceEffect(Reach);
}
