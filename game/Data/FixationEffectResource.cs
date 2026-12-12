using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Fixation (Rulebook §17): removes the area's oil, Toxic Cloud and the allies' chemical conditions; a random component
/// per condition and per <see cref="CellsPerComponent"/> cells, at most <see cref="MaxComponents"/>.
/// </summary>
[GlobalClass]
public partial class FixationEffectResource : SpellEffectResource
{
    /// <summary>Most components gained.</summary>
    [Export] public int MaxComponents { get; set; } = 3;

    /// <summary>Oiled or Toxic Cloud cells cleared per component gained.</summary>
    [Export] public int CellsPerComponent { get; set; } = 3;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => new FixationEffect(MaxComponents, CellsPerComponent);
}
