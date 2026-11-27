using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Spell effect content: raise a wall object on the clicked side of the caster (Cryo Barrier, Rulebook §12.4; Stone
/// Wall, §16), or a one-cell object on the clicked cell (Stone Pillar). Its visual is looked up by
/// <see cref="ObjectId"/> in <c>BoardView.ObjectVisuals</c>.
/// </summary>
[GlobalClass]
public partial class WallEffectResource : SpellEffectResource
{
    /// <summary>Content id of the object (e.g. <c>cryo_barrier</c>).</summary>
    [Export] public string ObjectId { get; set; } = "cryo_barrier";

    /// <summary>UI name of the object.</summary>
    [Export] public string ObjectName { get; set; } = "Cryo Barrier";

    /// <summary>Hit points of the whole wall.</summary>
    [Export] public int MaxHp { get; set; } = 20;

    /// <summary>Its thermal when raised.</summary>
    [Export] public int StartThermal { get; set; } = -4;

    /// <summary>At this thermal or above it melts.</summary>
    [Export] public int MeltThermal { get; set; }

    /// <summary>Thermal change at the end of every round.</summary>
    [Export] public int ThermalPerRound { get; set; } = 1;

    /// <summary>
    /// Stone (Rulebook §4.8, §16): it never melts (MeltThermal ignored), leaves rubble instead of water when destroyed,
    /// and stays after the combat.
    /// </summary>
    [Export] public bool Stone { get; set; }

    /// <summary>A one-cell object on the clicked empty cell (Stone Pillar) instead of a 3-cell line.</summary>
    [Export] public bool OneCell { get; set; }

    /// <inheritdoc />
    public override SpellEffect ToEffect()
    {
        if (ObjectId.Length == 0 || ObjectName.Length == 0 || MaxHp < 1 || (!Stone && StartThermal >= MeltThermal))
        {
            throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs an object id and name, MaxHp ≥ 1 and StartThermal below MeltThermal.");
        }

        return Stone
            ? new WallEffect(ObjectId, ObjectName, MaxHp, StartThermal, null, ThermalPerRound)
            {
                Leaves = Crpg.Core.Terrain.GroundState.Rubble,
                LastsAfterCombat = true,
                OneCell = OneCell,
            }
            : new WallEffect(ObjectId, ObjectName, MaxHp, StartThermal, MeltThermal, ThermalPerRound) { OneCell = OneCell };
    }
}
