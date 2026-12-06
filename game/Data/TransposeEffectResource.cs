using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Transpose (Rulebook §17): moves up to <see cref="MaxCells"/> cells of a water, oil or ice field onto chosen
/// connected cells within <see cref="Reach"/> of the caster.
/// </summary>
[GlobalClass]
public partial class TransposeEffectResource : SpellEffectResource
{
    /// <summary>Most cells moved.</summary>
    [Export] public int MaxCells { get; set; } = 6;

    /// <summary>How far from the caster the new cells may be.</summary>
    [Export] public int Reach { get; set; } = 6;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => new TransposeEffect(MaxCells, Reach);
}
