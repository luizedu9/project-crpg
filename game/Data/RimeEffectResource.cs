using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Rime (Rulebook §13): the area's wet cells freeze, the caster gains Heat per cell frozen.</summary>
[GlobalClass]
public partial class RimeEffectResource : SpellEffectResource
{
    /// <summary>Heat gained per cell frozen (1).</summary>
    [Export] public int HeatPerCell { get; set; } = 1;

    /// <summary>Most Heat gained in all (6).</summary>
    [Export] public int MaxHeat { get; set; } = 6;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => HeatPerCell >= 0 && MaxHeat >= 0
        ? new RimeEffect(HeatPerCell, MaxHeat)
        : throw new InvalidOperationException($"Content error: {ResourcePath} has a negative Heat.");
}
