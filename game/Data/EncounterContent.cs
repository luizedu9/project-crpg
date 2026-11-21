using Crpg.Core.Battle;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.Data;

/// <summary>An encounter mapped for the battle: Core placements plus each unit's visual scene (null = default).</summary>
public sealed record EncounterContent(IReadOnlyList<UnitPlacement> Placements, IReadOnlyDictionary<UnitId, PackedScene?> Visuals);
