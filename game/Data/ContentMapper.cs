using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;
using Godot;
using GridMap = Crpg.Core.Grid.GridMap;

namespace Crpg.Game.Data;

/// <summary>
/// Converts Godot content into Core definitions (PROJECT_SPEC §7). Fails loudly, naming the resource, on missing or malformed
/// data; rule-level checks (ranges, duplicates, start cells) are left to Core's setup validation.
/// </summary>
public static class ContentMapper
{
    /// <summary>Tile custom-data layer that marks walkable tiles.</summary>
    public const string WalkableLayer = "walkable";

    /// <summary>Tile custom-data layer that marks sight-blocking tiles.</summary>
    public const string BlocksSightLayer = "blocks_sight";

    /// <summary>The extra item an Elite carries (Rulebook §19: a Standard Vitality Salve).</summary>
    public const string EliteSalvePath = "res://content/consumables/vitality_salve_standard.tres";

    /// <summary>
    /// Builds a <see cref="GridMap"/> from a terrain layer authored from cell (0, 0) and an optional props layer over it.
    /// Cell (x, y) of the layers is <see cref="GridPos"/>(x, y); empty terrain cells are not walkable and do not block
    /// sight. A prop on a cell keeps it walkable only if both tiles are, and blocks sight if either does; props outside
    /// the terrain are ignored.
    /// </summary>
    public static GridMap ToGridMap(TileMapLayer terrain, TileMapLayer? props = null)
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
                var cell = new Vector2I(x, y);
                cells.Add(Combine(ReadFlags(terrain.GetCellTileData(cell)), props?.GetCellTileData(cell)));
            }
        }

        return new GridMap(used.End.X, used.End.Y, cells);
    }

    /// <summary>
    /// Maps an encounter's spawns to placements (ids default to <c>&lt;unit id&gt;-&lt;n&gt;</c>), unit visuals and
    /// portraits, and the sprites of every item carried by any unit.
    /// </summary>
    /// <summary>Key of a weapon ability's icon in <see cref="EncounterContent.AbilityIcons"/> (<c>longsword/slash</c>): ability ids repeat across weapons.</summary>
    public static string WeaponAbilityKey(string weaponId, string abilityId) => $"{weaponId}/{abilityId}";

    public static EncounterContent ToEncounter(EncounterResource encounter)
    {
        ArgumentNullException.ThrowIfNull(encounter);
        Require(encounter.Spawns.Count > 0, encounter, "has no spawns");
        var placements = new List<UnitPlacement>();
        var visuals = new Dictionary<UnitId, PackedScene?>();
        var portraits = new Dictionary<UnitId, Texture2D?>();
        var itemSprites = new Dictionary<string, Texture2D?>();
        var abilityIcons = new Dictionary<string, Texture2D?>();
        var counters = new Dictionary<string, int>();
        foreach (var spawn in encounter.Spawns)
        {
            Require(spawn?.Unit is not null, encounter, "has a spawn without a unit");
            var unit = spawn!.Unit;
            counters[unit.Id] = counters.GetValueOrDefault(unit.Id) + 1;
            var id = new UnitId(spawn.Id.Length > 0 ? spawn.Id : $"{unit.Id}-{counters[unit.Id]}");
            var definition = ToUnit(unit);
            if (spawn.Elite)
            {
                Require(spawn.Faction != Faction.Player, encounter, $"makes the hero '{unit.Id}' an Elite");
                var salve = GD.Load<ConsumableResource>(EliteSalvePath)
                    ?? throw new InvalidOperationException($"Missing Elite salve '{EliteSalvePath}'.");
                definition = EliteTemplate.Apply(definition, ToConsumable(salve));
                itemSprites[salve.Id] = salve.Sprite;
            }

            placements.Add(new UnitPlacement(
                id, definition, spawn.Faction, new GridPos(spawn.Cell.X, spawn.Cell.Y), spawn.Facing, spawn.PatrolRadius,
                spawn.Hidden));
            visuals[id] = unit.VisualScene;
            portraits[id] = unit.Portrait;
            foreach (var offer in unit.Shop)
            {
                itemSprites[offer.Item!.Id] = offer.Item.Sprite; // a vendor's wares (Rulebook §8.7)
            }

            foreach (var stack in unit.Items)
            {
                if (stack?.Item is { } item)
                {
                    itemSprites[item.Id] = item.Sprite;
                }

                if (stack?.Item is WeaponResource weapon)
                {
                    foreach (var ability in weapon.Abilities.Where(a => a is not null))
                    {
                        abilityIcons[WeaponAbilityKey(weapon.Id, ability.Id)] = ability.Icon;
                    }
                }
            }

            foreach (var ability in unit.InnateAbilities.Where(a => a is not null))
            {
                abilityIcons[ability.Id] = ability.Icon;
            }

            foreach (var spell in unit.Spells.Where(s => s is not null))
            {
                abilityIcons[spell.Id] = spell.Icon;
            }
        }

        var water = encounter.Water.Select(c => new GridPos(c.X, c.Y)).ToList();
        var mode = encounter.Exploration ? BattleMode.Exploration : BattleMode.Battle;
        var ground = encounter.Oil.Select(c => (new GridPos(c.X, c.Y), GroundState.Oil))
            .Concat(encounter.Rubble.Select(c => (new GridPos(c.X, c.Y), GroundState.Rubble)))
            .ToList();
        return new EncounterContent(placements, visuals, itemSprites, abilityIcons, portraits, water, mode, ground);
    }

    /// <summary>Maps unit content; throws on missing ids, names or null entries.</summary>
    public static UnitDefinition ToUnit(UnitResource unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        RequireIdentity(unit, unit.Id, unit.Name);
        Require(unit.Items.All(s => s?.Item is not null), unit, "has an empty item entry");
        Require(unit.InnateAbilities.All(a => a is not null), unit, "has an empty innate ability slot");
        Require(unit.Spells.All(s => s is not null), unit, "has an empty spell slot");
        Require(unit.MaxMana >= 0, unit, "has a negative MaxMana");
        Require(unit.NaturalArmor >= 0, unit, "has negative natural armor");
        Require(unit.Gold >= 0, unit, "starts with negative gold");
        Require(unit.XpReward >= 0, unit, "has a negative XP reward");
        Require(unit.Shop.All(o => o?.Item is not null), unit, "has an empty shop entry");
        Require(unit.Shop.All(o => o.Price >= 0 && o.Stock >= 1), unit, "has a shop offer with a negative price or no stock");
        var resistances = new Dictionary<DamageType, int>();
        foreach (var (name, value) in unit.Resistances)
        {
            Require(Enum.TryParse<DamageType>(name, out var type) && Enum.IsDefined(type), unit,
                $"has a Resistance for unknown damage type '{name}'");
            resistances[type] = value;
        }

        var attributes = new Attributes(unit.Might, unit.Finesse, unit.Intellect, unit.Resilience);
        var points = AttributeRules.Default.Points;
        Require(attributes.Total == points, unit, $"spends {attributes.Total} attribute points; must be {points}");
        var items = new List<ItemStack>();
        var equipment = new Dictionary<EquipmentSlot, string>();
        foreach (var stack in unit.Items)
        {
            var item = ToItem(stack.Item!);
            items.Add(new ItemStack(item, stack.Quantity));
            if (stack.Equipped)
            {
                Require(item.IsEquippable, unit, $"starts with '{item.Id}' equipped, but it fits no slot");
                Require(equipment.TryAdd(item.Slots[0], item.Id), unit, $"starts with two items in {item.Slots[0]}");
            }
        }

        return new UnitDefinition(
            unit.Id, unit.Name, unit.MaxHp, RulesConfig.Default.BaseDefense + unit.NaturalArmor, unit.Stride, attributes,
            items,
            unit.InnateAbilities.Select(a => ToAbility(a, AbilitySource.Innate)).ToList(),
            equipment,
            unit.MaxMana,
            unit.Spells.Select(ToSpell).ToList())
        {
            RubbleImmunity = unit.RubbleImmunity,
            NeverActs = unit.NeverActs,
            Gold = unit.Gold,
            XpReward = unit.XpReward,
            Shop = unit.Shop.Select(o => new ShopOffer(ToItem(o.Item!), o.Price, o.Stock, o.Quantity)).ToList(),
            Greeting = unit.Greeting,
            Resistances = resistances,
        };
    }

    /// <summary>Maps item content (weapon, ammunition, consumable, reagent or gear).</summary>
    public static ItemDefinition ToItem(ItemResource item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item switch
        {
            WeaponResource weapon => ToWeapon(weapon),
            AmmunitionResource ammunition => ToAmmunition(ammunition),
            ConsumableResource consumable => ToConsumable(consumable),
            ReagentResource reagent => ToReagent(reagent),
            GearResource gear => ToGear(gear),
            _ => throw new InvalidOperationException($"Content error: {item.ResourcePath} is an unknown item kind."),
        };
    }

    /// <summary>
    /// Maps worn gear (Rulebook §8.8, §8.9): its slot (a ring fits both ring slots); throws for the right hand or the
    /// Ammunition slot, or a negative bonus other than Stride.
    /// </summary>
    public static GearDefinition ToGear(GearResource gear)
    {
        ArgumentNullException.ThrowIfNull(gear);
        RequireIdentity(gear, gear.Id, gear.Name);
        Require(gear.Slot is not (EquipmentSlot.RightHand or EquipmentSlot.Ammunition), gear,
            "must be worn in a body slot or the left hand");
        Require(gear.Defense >= 0 && gear.KineticPerStride >= 0 && gear.ThermalLimit >= 0 && gear.JumpRange >= 0
            && gear.StoneDiscount >= 0, gear, "has a negative bonus (only Stride may be negative)");
        IReadOnlyList<EquipmentSlot> slots = gear.Slot is EquipmentSlot.Ring1 or EquipmentSlot.Ring2
            ? [EquipmentSlot.Ring1, EquipmentSlot.Ring2]
            : [gear.Slot];
        return new GearDefinition(gear.Id, gear.Name, slots)
        {
            Description = gear.Description,
            Bonuses = new GearBonuses
            {
                Defense = gear.Defense,
                Stride = gear.Stride,
                KineticPerStride = gear.KineticPerStride,
                ThermalLimit = gear.ThermalLimit,
                JumpRange = gear.JumpRange,
                StoneDiscount = gear.StoneDiscount,
            },
        };
    }

    /// <summary>Maps Reagent content (Rulebook §8.5).</summary>
    public static ReagentDefinition ToReagent(ReagentResource reagent)
    {
        ArgumentNullException.ThrowIfNull(reagent);
        RequireIdentity(reagent, reagent.Id, reagent.Name);
        return new ReagentDefinition(reagent.Id, reagent.Name) { Description = reagent.Description };
    }

    /// <summary>Maps weapon content: right hand, plus the left hand when it can be dual wielded.</summary>
    public static WeaponDefinition ToWeapon(WeaponResource weapon)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        RequireIdentity(weapon, weapon.Id, weapon.Name);
        Require(weapon.Abilities.All(a => a is not null), weapon, "has an empty ability slot");
        Require(!(weapon.TwoHanded && weapon.OffHand), weapon, "can't be both two-handed and held in the left hand");
        IReadOnlyList<EquipmentSlot> slots = weapon.OffHand
            ? [EquipmentSlot.RightHand, EquipmentSlot.LeftHand]
            : [EquipmentSlot.RightHand];
        return new WeaponDefinition(
            weapon.Id, weapon.Name, weapon.Abilities.Select(a => ToAbility(a, AbilitySource.Weapon)).ToList())
        {
            Description = weapon.Description,
            TwoHanded = weapon.TwoHanded,
            Slots = slots,
        };
    }

    /// <summary>Maps ammunition content.</summary>
    public static AmmunitionDefinition ToAmmunition(AmmunitionResource ammunition)
    {
        ArgumentNullException.ThrowIfNull(ammunition);
        RequireIdentity(ammunition, ammunition.Id, ammunition.Name);
        Require(ammunition.OnHit.All(e => e is not null), ammunition, "has an empty on-hit effect slot");
        DiceExpression? bonus = null;
        if (ammunition.BonusDamage.Length > 0)
        {
            Require(
                DiceExpression.TryParse(ammunition.BonusDamage, out var dice),
                ammunition,
                $"has invalid bonus damage '{ammunition.BonusDamage}'");
            bonus = dice;
        }

        return new AmmunitionDefinition(
            ammunition.Id, ammunition.Name, ammunition.AmmoType, ammunition.OnHit.Select(e => e.ToEffect()).ToList())
        {
            Description = ammunition.Description,
            BonusDamage = bonus,
        };
    }

    /// <summary>
    /// Maps consumable content (mana dice, then healing dice, or rousing); throws without an effect, with unparsable dice or with a
    /// negative cost.
    /// </summary>
    public static ConsumableDefinition ToConsumable(ConsumableResource consumable)
    {
        ArgumentNullException.ThrowIfNull(consumable);
        RequireIdentity(consumable, consumable.Id, consumable.Name);
        var effects = new List<ConsumableEffect>();
        if (consumable.RestoreMana.Length > 0)
        {
            effects.Add(new RestoreManaEffect(ParseDice(consumable, consumable.RestoreMana, "mana")));
        }

        if (consumable.Heal.Length > 0)
        {
            effects.Add(new HealEffect(ParseDice(consumable, consumable.Heal, "healing")));
        }

        if (consumable.Kinetic != 0)
        {
            Require(consumable.Kinetic > 0, consumable, "has negative Kinetic");
            effects.Add(new GainKineticEffect(consumable.Kinetic));
        }

        if (consumable.Temper != 0)
        {
            Require(consumable.Temper > 0, consumable, "has negative Temper");
            effects.Add(new TemperEffect(consumable.Temper));
        }

        if (consumable.Condition.Length > 0)
        {
            Require(RulesConfig.Default.Conditions.All.Any(c => c.Id == consumable.Condition), consumable,
                $"gives unknown condition '{consumable.Condition}'");
            effects.Add(new GainConditionEffect(consumable.Condition));
        }

        if (consumable.Rouse)
        {
            Require(effects.Count == 0, consumable, "mixes Rouse with other effects");
            effects.Add(new RouseEffect());
        }

        Require(effects.Count > 0, consumable, "has no effect (set RestoreMana, Heal, Kinetic, Temper, Condition or Rouse)");
        Require(consumable.CostTokens >= 0, consumable, "has a negative cost");
        return new ConsumableDefinition(consumable.Id, consumable.Name, effects)
        {
            Description = consumable.Description,
            Cost = new ItemUseCost(consumable.CostTokens),
        };
    }

    private static DiceExpression ParseDice(Resource resource, string text, string what)
    {
        Require(DiceExpression.TryParse(text, out var dice), resource, $"has invalid {what} dice '{text}'");
        return dice;
    }

    /// <summary>
    /// Maps weapon or innate ability content (<paramref name="source"/> comes from where it is listed); the damage text
    /// must parse as a dice expression.
    /// </summary>
    public static AbilityDefinition ToAbility(AbilityResource ability, AbilitySource source)
    {
        ArgumentNullException.ThrowIfNull(ability);
        RequireIdentity(ability, ability.Id, ability.Name);
        Require(DiceExpression.TryParse(ability.Damage, out var damage), ability, $"has invalid damage '{ability.Damage}'");
        return new AbilityDefinition(
            new AbilityId(ability.Id), ability.Name, ability.Description, source, ability.Delivery, ability.MinRange,
            ability.MaxRange, ability.RequiresLineOfSight, ability.TargetRule, damage, ability.DamageType, ability.Cost,
            ability.VisualId, ability.ConsumesWeapon, Ammunition: ability.UsesAmmunition ? ability.AmmoType : null);
    }

    /// <summary>Maps spell content to an ability with <see cref="AbilitySource.Spell"/>.</summary>
    public static AbilityDefinition ToSpell(SpellResource spell)
    {
        ArgumentNullException.ThrowIfNull(spell);
        RequireIdentity(spell, spell.Id, spell.Name);
        Require(spell.Effects.Count > 0 && spell.Effects.All(e => e is not null), spell, "needs effects and no empty slot");
        Require(spell.Cost == AbilityCost.Reaction || spell.Tokens is >= 1 and <= 3, spell, "needs 1 to 3 action tokens");
        var effects = spell.Effects.Select(e => e.ToEffect()).ToList();
        var shown = effects.OfType<DamageEffect>().Select(e => (DiceExpression?)e.Damage).FirstOrDefault()
            ?? effects.OfType<PushEffect>().Select(e => (DiceExpression?)e.CollisionDamage).FirstOrDefault()
            ?? effects.OfType<PullEffect>().Select(e => (DiceExpression?)e.CollisionDamage).FirstOrDefault()
            ?? effects.OfType<GravityWellEffect>().Select(e => (DiceExpression?)e.Damage).FirstOrDefault()
            ?? effects.OfType<DropEffect>().Select(e => (DiceExpression?)e.Damage).FirstOrDefault()
            ?? effects.OfType<SlideEffect>().Select(e => (DiceExpression?)e.CollisionDamage).FirstOrDefault()
            ?? effects.OfType<FractureEffect>().Select(e => (DiceExpression?)e.ObjectDamage).FirstOrDefault()
            ?? new DiceExpression(1, 1);
        return new AbilityDefinition(
            new AbilityId(spell.Id), spell.Name, spell.Description, AbilitySource.Spell, spell.Delivery, spell.MinRange,
            spell.MaxRange, spell.RequiresLineOfSight, spell.TargetRule, shown, spell.DamageType, spell.Cost,
            spell.VisualId,
            Spell: new SpellDefinition(spell.School, ToCost(spell), effects, spell.CasterThermal)
            {
                TargetCondition = spell.TargetCondition.Length > 0 ? spell.TargetCondition : null,
                Area = ToArea(spell),
                Conductor = spell.Conductor.Length > 0 ? spell.Conductor : null,
                JumpRange = spell.JumpRange,
                MaxJumps = spell.MaxJumps,
                JumpDamage = spell.JumpDamage.Length > 0 ? ParseDice(spell, spell.JumpDamage, "jump") : null,
                SecondTarget = spell.SecondTarget,
                PairRange = spell.PairRange,
                SparesCaster = spell.SparesCaster,
                SpendsTargetCondition = spell.SpendsTargetCondition,
                CasterCondition = spell.CasterCondition.Length > 0 ? spell.CasterCondition : null,
            },
            Ammunition: spell.UsesAmmunition ? spell.AmmoType : null)
        {
            Tokens = spell.Tokens,
            Attack = spell.AttackAttribute,
        };
    }

    /// <summary>The spell's area of effect, or null; throws on a non-positive size.</summary>
    private static SpellArea? ToArea(SpellResource spell)
    {
        if (spell.AreaShape == SpellAreaShape.None)
        {
            return null;
        }

        Require(spell.AreaSize > 0, spell, "needs a positive AreaSize");
        return spell.AreaShape switch
        {
            SpellAreaShape.Radius => new RadiusArea(spell.AreaSize),
            SpellAreaShape.Line => new LineArea(spell.AreaSize),
            SpellAreaShape.Square => new SquareArea(),
            _ => new ConeArea(spell.AreaSize),
        };
    }

    /// <summary>
    /// Every spell costs mana; Kinetic spells cost kinetic too (all of it with <c>SpendAllKinetic</c>; none for a spell
    /// that produces kinetic, which Core's setup checks), Thermal spells none — they may pay heat or cold instead
    /// (<c>CostThermal</c>, Rulebook §9.5).
    /// </summary>
    private static EnergyCost ToCost(SpellResource spell)
    {
        Require(spell.CostKinetic >= 0 && spell.CostMana >= 0, spell, "has a negative cost");
        Require(spell.School == SpellSchool.Thermal || spell.CostThermal == 0, spell, "is not a Thermal spell but costs thermal");
        if (spell.School is SpellSchool.Kinetic or SpellSchool.Gravity)
        {
            return spell.SpendAllKinetic ? new AllKineticAndManaCost(spell.CostKinetic, spell.CostMana)
                : spell.CostKinetic == 0 ? new ManaCost(spell.CostMana) // produces kinetic instead (Absorb Impact)
                : new ResourceAndManaCost(EnergyKind.Kinetic, spell.CostKinetic, spell.CostMana);
        }

        Require(spell.CostKinetic == 0 && !spell.SpendAllKinetic, spell, "is not a Kinetic or Gravity spell but costs kinetic");
        Require(spell.CostWater >= 0 && (spell.School == SpellSchool.Flow || spell.CostWater == 0), spell,
            "is not a Flow spell but costs water");
        if (spell.CostWater > 0)
        {
            return new WaterAndManaCost(spell.CostWater, spell.CostMana, spell.WaterUpTo);
        }

        Require(spell.CostStone >= 0 && (spell.School == SpellSchool.Matter || spell.CostStone == 0), spell,
            "costs stone but is not a Matter spell");
        if (spell.CostStone > 0)
        {
            return new StoneAndManaCost(spell.CostStone, spell.CostMana);
        }

        Require(!spell.CostCharged || spell.School == SpellSchool.Light, spell, "costs a Charged but is not a Light spell");
        Require(spell.CostRubble >= 0 && (spell.School == SpellSchool.Chemistry || spell.CostRubble == 0), spell,
            "costs rubble but is not a Chemistry spell");
        Require(spell.CostReagents.Count == 0 || spell.School == SpellSchool.Chemistry, spell,
            "costs Reagents but is not a Chemistry spell");
        if (spell.CostRubble > 0)
        {
            return new RubbleAndManaCost(spell.CostRubble, spell.CostMana);
        }

        if (spell.CostReagents.Count > 0)
        {
            Require(spell.CostReagents.All(r => r is not null && r.Id.Length > 0), spell, "has an empty Reagent cost slot");
            return new ReagentAndManaCost(
                spell.CostReagents.GroupBy(r => r.Id).Select(g => new ReagentCost(g.Key, g.Count())).ToList(),
                spell.CostMana);
        }

        if (spell.CostCharged)
        {
            return new ChargedAndManaCost(spell.CostMana);
        }

        return spell.CostThermal == 0 ? new ManaCost(spell.CostMana) : new ThermalAndManaCost(spell.CostThermal, spell.CostMana);
    }

    private static CellFlags Combine(CellFlags floor, TileData? prop)
    {
        if (prop is null)
        {
            return floor;
        }

        var top = ReadFlags(prop);
        return (floor & top & CellFlags.Walkable) | ((floor | top) & CellFlags.BlocksSight);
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
