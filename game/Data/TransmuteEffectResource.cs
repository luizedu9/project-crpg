using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Transmute (Rulebook §17): converts the target's ground state on its connected cells within
/// <see cref="Reach"/>, or a whole cloud; the option picks the conversion.
/// </summary>
[GlobalClass]
public partial class TransmuteEffectResource : SpellEffectResource
{
    /// <summary>How far from the target cell the connected cells change.</summary>
    [Export] public int Reach { get; set; } = 3;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => new TransmuteEffect(Reach);
}
