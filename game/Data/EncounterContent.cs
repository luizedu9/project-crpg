using Crpg.Core.Battle;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// An encounter mapped for the battle: Core placements, each unit's visual scene (null = default) and each weapon's
/// sprite by weapon id (null = none).
/// </summary>
public sealed record EncounterContent(
    IReadOnlyList<UnitPlacement> Placements,
    IReadOnlyDictionary<UnitId, PackedScene?> Visuals,
    IReadOnlyDictionary<string, Texture2D?> WeaponSprites);
