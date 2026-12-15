using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// An encounter mapped for the battle: Core placements, each unit's visual scene (null = default) and each item's
/// sprite by item id (null = none) and action bar icons (null = none): innate abilities and spells by ability id, weapon
/// abilities by <see cref="ContentMapper.WeaponAbilityKey"/>; each unit's turn-order portrait (null = none) and, for a
/// unit with Heat looks, its Ice, Warm and Fire portraits (PROJECT_SPEC §6); the cells that start wet; a battle or an
/// exploration encounter.
/// </summary>
public sealed record EncounterContent(
    IReadOnlyList<UnitPlacement> Placements,
    IReadOnlyDictionary<UnitId, PackedScene?> Visuals,
    IReadOnlyDictionary<string, Texture2D?> ItemSprites,
    IReadOnlyDictionary<string, Texture2D?> AbilityIcons,
    IReadOnlyDictionary<UnitId, Texture2D?> Portraits,
    IReadOnlyDictionary<UnitId, IReadOnlyList<Texture2D>> HeatPortraits,
    IReadOnlyList<GridPos> Water,
    BattleMode Mode,
    IReadOnlyList<(GridPos Cell, GroundState State)> Ground);
