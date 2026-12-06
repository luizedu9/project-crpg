using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Wind (Rulebook §13): moves or disperses the clouds within reach, and feeds the fires there.</summary>
[GlobalClass]
public partial class WindEffectResource : SpellEffectResource
{
    /// <summary>How far from the caster a cloud or fire is reached (6).</summary>
    [Export] public int Reach { get; set; } = 6;

    /// <summary>Most cells a cloud moves (4).</summary>
    [Export] public int Cells { get; set; } = 4;

    /// <summary>Round ends a burning cell within reach gains (1).</summary>
    [Export] public int BurningRounds { get; set; } = 1;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Reach >= 1 && Cells >= 1 && BurningRounds >= 0
        ? new WindEffect(Reach, Cells, BurningRounds)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs a reach and cells of 1+.");
}
