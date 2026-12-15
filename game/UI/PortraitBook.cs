using Crpg.Core.Magic;
using Crpg.Core.Units;
using Crpg.Game.Presentation.Units;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Each unit's portrait for the HUD (null = initials). A unit with Heat looks (PROJECT_SPEC §6) has three — Ice, Warm,
/// Fire — and shows the one for its Heat (<see cref="HeatStage"/>).
/// </summary>
public sealed class PortraitBook(
    IReadOnlyDictionary<UnitId, Texture2D?> portraits,
    IReadOnlyDictionary<UnitId, IReadOnlyList<Texture2D>> heatPortraits)
{
    /// <summary>No portraits: every unit shows its initials.</summary>
    public static PortraitBook Empty { get; } =
        new(new Dictionary<UnitId, Texture2D?>(), new Dictionary<UnitId, IReadOnlyList<Texture2D>>());

    /// <summary>The portrait of <paramref name="unit"/> at its current Heat.</summary>
    public Texture2D? For(Unit unit) =>
        unit.HasPool(PoolKind.Heat) ? For(unit.Id, unit.Heat.Value, unit.Heat.Max) : portraits.GetValueOrDefault(unit.Id);

    /// <summary>The portrait of <paramref name="id"/> at <paramref name="heat"/> out of <paramref name="maxHeat"/>.</summary>
    public Texture2D? For(UnitId id, int heat, int maxHeat) =>
        heatPortraits.TryGetValue(id, out var looks) && looks.Count == 3
            ? looks[(int)HeatStages.Of(heat, maxHeat)]
            : portraits.GetValueOrDefault(id);
}
