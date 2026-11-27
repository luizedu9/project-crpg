using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Flashpoint (Rulebook §12.3): up to N wet cells of the area, picked by the caster, boil into steam.</summary>
[GlobalClass]
public partial class ChosenBoilEffectResource : SpellEffectResource
{
    /// <summary>Most wet cells the caster may pick (2).</summary>
    [Export] public int MaxCells { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => MaxCells > 0
        ? new ChosenBoilEffect(MaxCells)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs a positive MaxCells.");
}
