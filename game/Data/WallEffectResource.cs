using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Spell effect content: raise a wall object on the clicked side of the caster (Cryo Barrier, Rulebook §12.4). Its visual
/// is looked up by <see cref="ObjectId"/> in <c>BoardView.ObjectVisuals</c>.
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

    /// <inheritdoc />
    public override SpellEffect ToEffect()
    {
        if (ObjectId.Length == 0 || ObjectName.Length == 0 || MaxHp < 1 || StartThermal >= MeltThermal)
        {
            throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs an object id and name, MaxHp ≥ 1 and StartThermal below MeltThermal.");
        }

        return new WallEffect(ObjectId, ObjectName, MaxHp, StartThermal, MeltThermal, ThermalPerRound);
    }
}
