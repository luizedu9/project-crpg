using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;
using Godot;
using GridMap = Crpg.Core.Grid.GridMap;

namespace Crpg.Game.Data;

/// <summary>
/// Converts Godot content into Core definitions (spec §7.8). Fails loudly, naming the resource, on missing or malformed
/// data; rule-level checks (ranges, duplicates, start cells) are left to Core's setup validation.
/// </summary>
public static class ContentMapper
{
    /// <summary>Tile custom-data layer that marks walkable tiles.</summary>
    public const string WalkableLayer = "walkable";

    /// <summary>Tile custom-data layer that marks sight-blocking tiles.</summary>
    public const string BlocksSightLayer = "blocks_sight";

    /// <summary>
    /// Builds a <see cref="GridMap"/> from a terrain layer authored from cell (0, 0). Cell (x, y) of the layer is
    /// <see cref="GridPos"/>(x, y); empty cells are not walkable and do not block sight.
    /// </summary>
    public static GridMap ToGridMap(TileMapLayer terrain)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        var used = terrain.GetUsedRect();
        if (used.Position.X < 0 || used.Position.Y < 0 || used.Size.X == 0)
        {
            throw new InvalidOperationException(
                $"Terrain '{terrain.Name}' must be non-empty and start at cell (0, 0); used rect is {used}.");
        }

        var cells = new List<CellFlags>(used.End.X * used.End.Y);
        for (var y = 0; y < used.End.Y; y++)
        {
            for (var x = 0; x < used.End.X; x++)
            {
                cells.Add(ReadFlags(terrain.GetCellTileData(new Vector2I(x, y))));
            }
        }

        return new GridMap(used.End.X, used.End.Y, cells);
    }

    /// <summary>
    /// Maps an encounter's spawns to placements (ids default to <c>&lt;unit id&gt;-&lt;n&gt;</c>), unit visuals and the
    /// sprites of every weapon carried by any unit.
    /// </summary>
    public static EncounterContent ToEncounter(EncounterResource encounter)
    {
        ArgumentNullException.ThrowIfNull(encounter);
        Require(encounter.Spawns.Count > 0, encounter, "has no spawns");
        var placements = new List<UnitPlacement>();
        var visuals = new Dictionary<UnitId, PackedScene?>();
        var weaponSprites = new Dictionary<string, Texture2D?>();
        var counters = new Dictionary<string, int>();
        foreach (var spawn in encounter.Spawns)
        {
            Require(spawn?.Unit is not null, encounter, "has a spawn without a unit");
            var unit = spawn!.Unit;
            counters[unit.Id] = counters.GetValueOrDefault(unit.Id) + 1;
            var id = new UnitId(spawn.Id.Length > 0 ? spawn.Id : $"{unit.Id}-{counters[unit.Id]}");
            placements.Add(new UnitPlacement(id, ToUnit(unit), spawn.Faction, new GridPos(spawn.Cell.X, spawn.Cell.Y)));
            visuals[id] = unit.VisualScene;
            foreach (var weapon in unit.Weapons)
            {
                weaponSprites[weapon.Id] = weapon.Sprite;
            }
        }

        return new EncounterContent(placements, visuals, weaponSprites);
    }

    /// <summary>Maps unit content; throws on missing ids, names or null entries.</summary>
    public static UnitDefinition ToUnit(UnitResource unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        RequireIdentity(unit, unit.Id, unit.Name);
        Require(unit.Weapons.All(w => w is not null), unit, "has an empty weapon slot");
        Require(unit.InnateAbilities.All(a => a is not null), unit, "has an empty innate ability slot");
        Require(
            unit.StartingWeapon is null || unit.Weapons.Contains(unit.StartingWeapon),
            unit,
            "starts with a weapon that is not in its Weapons");
        return new UnitDefinition(
            unit.Id, unit.Name, unit.MaxHp, unit.ArmorClass, unit.Speed, unit.InitiativeBonus,
            unit.Weapons.Select(ToWeapon).ToList(),
            unit.InnateAbilities.Select(ToAbility).ToList(),
            unit.StartingWeapon?.Id);
    }

    /// <summary>Maps weapon content.</summary>
    public static WeaponDefinition ToWeapon(WeaponResource weapon)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        RequireIdentity(weapon, weapon.Id, weapon.Name);
        Require(weapon.Abilities.All(a => a is not null), weapon, "has an empty ability slot");
        return new WeaponDefinition(weapon.Id, weapon.Name, weapon.Abilities.Select(ToAbility).ToList());
    }

    /// <summary>Maps ability content; the damage text must parse as a dice expression.</summary>
    public static AbilityDefinition ToAbility(AbilityResource ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        RequireIdentity(ability, ability.Id, ability.Name);
        Require(DiceExpression.TryParse(ability.Damage, out var damage), ability, $"has invalid damage '{ability.Damage}'");
        return new AbilityDefinition(
            new AbilityId(ability.Id), ability.Name, ability.Description, ability.Kind, ability.MinRange, ability.MaxRange,
            ability.RequiresLineOfSight, ability.TargetRule, ability.AttackBonus, damage, ability.DamageType, ability.Cost,
            ability.VisualId, ability.ConsumesWeapon);
    }

    private static CellFlags ReadFlags(TileData? tile)
    {
        if (tile is null)
        {
            return CellFlags.None;
        }

        var walkable = tile.GetCustomData(WalkableLayer).AsBool() ? CellFlags.Walkable : CellFlags.None;
        var blocks = tile.GetCustomData(BlocksSightLayer).AsBool() ? CellFlags.BlocksSight : CellFlags.None;
        return walkable | blocks;
    }

    private static void RequireIdentity(Resource resource, string id, string name)
    {
        Require(id.Length > 0, resource, "has no Id");
        Require(name.Length > 0, resource, "has no Name");
    }

    private static void Require(bool condition, Resource resource, string problem)
    {
        if (!condition)
        {
            var where = resource.ResourcePath.Length > 0 ? resource.ResourcePath : resource.GetType().Name;
            throw new InvalidOperationException($"Content error: {where} {problem}.");
        }
    }
}
