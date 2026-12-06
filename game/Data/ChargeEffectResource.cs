using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Charge effect content (Juggernaut, Rulebook §10): the caster charges through enemies in a straight line.</summary>
[GlobalClass]
public partial class ChargeEffectResource : SpellEffectResource
{
    /// <summary>Most cells charged (6).</summary>
    [Export] public int Cells { get; set; } = 6;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Cells > 0
        ? new ChargeEffect(Cells)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs positive Cells.");
}
