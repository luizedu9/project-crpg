using Crpg.Core.Abilities;
using Crpg.Core.Conditions;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;

namespace Crpg.Core.Units;

/// <summary>Runtime state of one unit in a battle. Read-only outside Core; only <c>BattleEngine</c> mutates it.</summary>
public sealed class Unit
{
    private readonly List<ActiveCondition> _conditions = [];
    private readonly AttributeRules _attributeRules;
    private readonly IReadOnlyList<GridPos>? _objectCells;

    /// <summary>
    /// Creates a unit at <paramref name="position"/>. An ambient object may span <paramref name="cells"/> (its
    /// <paramref name="position"/> is the first); it starts at its own thermal.
    /// </summary>
    internal Unit(
        UnitId id,
        UnitDefinition definition,
        Faction faction,
        GridPos position,
        RulesConfig rules,
        IReadOnlyList<GridPos>? cells = null)
    {
        var a = definition.Attributes;
        var magic = rules.Magic;
        _attributeRules = rules.Attributes;
        MaxHp = definition.MaxHp + (a.Resilience * _attributeRules.HpPerResilience);
        var maxMana = definition.MaxMana + (a.Intellect * _attributeRules.ManaPerIntellect);
        var thermal = a.Resilience * _attributeRules.ThermalPerResilience;
        var start = definition.Ambient?.StartThermal ?? 0;
        Mana = ResourcePool.Create(0, maxMana, maxMana);
        Kinetic = ResourcePool.Create(0, magic.KineticMax + (a.Might * _attributeRules.KineticPerMight), 0);
        Thermal = ResourcePool.Create(
            Math.Min(magic.ThermalMin - thermal, start), Math.Max(magic.ThermalMax + thermal, start), start);
        _objectCells = definition.IsObject ? cells ?? [position] : null;
        Id = id;
        Definition = definition;
        Faction = faction;
        Position = position;
        Home = position;
        Hp = MaxHp;
        Inventory = new Inventory(definition.Items, definition.StartingEquipment);
    }

    /// <summary>Battle identity.</summary>
    public UnitId Id { get; }

    /// <summary>Content this unit was created from.</summary>
    public UnitDefinition Definition { get; }

    /// <summary>Side the unit fights for.</summary>
    public Faction Faction { get; }

    /// <summary>
    /// Where the unit looks (PROJECT_SPEC §3.15.3): set at placement, then the direction of its last walking step.
    /// </summary>
    public Facing Facing { get; internal set; } = Facing.East;

    /// <summary>The cell it was placed on: a patrol never leaves <see cref="PatrolRadius"/> of it (PROJECT_SPEC §3.15.6).</summary>
    public GridPos Home { get; }

    /// <summary>How far (octagonal) it may wander from <see cref="Home"/> on patrol outside combat; 0 = stands still.</summary>
    public int PatrolRadius { get; internal init; }

    /// <summary>World ticks until its next patrol action; negative = not rolled yet.</summary>
    internal int PatrolCountdown { get; set; } = -1;

    /// <summary>Current cell (the single source of truth for the unit's location).</summary>
    public GridPos Position { get; internal set; }

    /// <summary>Every cell the unit occupies: its position, or all the cells of an ambient object (an Ice Wall).</summary>
    public IReadOnlyList<GridPos> Cells => _objectCells ?? [Position];

    /// <summary>True for ambient objects (no turns, no side; MAGIC_SPEC §7.5).</summary>
    public bool IsObject => Definition.IsObject;

    /// <summary>True when the unit stands on (or, for an object, covers) <paramref name="cell"/>.</summary>
    public bool Occupies(GridPos cell) => _objectCells?.Contains(cell) ?? Position == cell;

    /// <summary>Current hit points, never below 0.</summary>
    public int Hp { get; internal set; }

    /// <summary>Resources for the current turn; <see cref="TurnResources.None"/> outside its turn.</summary>
    public TurnResources Resources { get; internal set; }

    /// <summary>
    /// The reaction (spec §3.9): one per round — an opportunity attack or a reaction spell. Available at the start of the
    /// battle, spent by using it (declining keeps it), refreshed at the start of the unit's own turn; it lasts past that turn.
    /// </summary>
    public bool HasReaction { get; internal set; } = true;

    /// <summary>
    /// The unit may react now: it has its reaction and no condition forbids reacting (Arrested). Opportunity attacks and
    /// reaction spells both need it.
    /// </summary>
    public bool CanReact => HasReaction && ConditionRules.AllowsReactions(_conditions);

    /// <summary>Bag and equipment (spec §3.12).</summary>
    public Inventory Inventory { get; }

    /// <summary>The weapon in the right hand; null when unarmed.</summary>
    public WeaponDefinition? EquippedWeapon => Inventory.Weapon;

    /// <summary>The stack in the Ammunition slot; null when empty.</summary>
    public ItemStack? EquippedAmmunition => Inventory.Ammunition;

    /// <summary>Mana pool (MAGIC_SPEC §3.1); starts full.</summary>
    public ResourcePool Mana { get; internal set; }

    /// <summary>Kinetic pool (MAGIC_SPEC §3.2); starts at 0.</summary>
    public ResourcePool Kinetic { get; internal set; }

    /// <summary>Thermal pool (MAGIC_SPEC §3.3); negative = cold, positive = hot; starts at 0.</summary>
    public ResourcePool Thermal { get; internal set; }

    /// <summary>Conditions on the unit now (e.g. Overheated), in the order they were first applied.</summary>
    public IReadOnlyList<ActiveCondition> Conditions => _conditions;

    /// <summary>True when the unit has the condition <paramref name="conditionId"/>.</summary>
    public bool HasCondition(string conditionId) => _conditions.Any(c => c.Definition.Id == conditionId);

    /// <summary>Mass from the definition (kinetic spells).</summary>
    public int Mass => Definition.Mass;

    /// <summary>The pool of <paramref name="kind"/>.</summary>
    public ResourcePool Pool(PoolKind kind) => kind switch
    {
        PoolKind.Mana => Mana,
        PoolKind.Kinetic => Kinetic,
        PoolKind.Thermal => Thermal,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown pool."),
    };

    /// <summary>Replaces the pool of <paramref name="kind"/>.</summary>
    internal void SetPool(PoolKind kind, ResourcePool pool)
    {
        switch (kind)
        {
            case PoolKind.Mana: Mana = pool; break;
            case PoolKind.Kinetic: Kinetic = pool; break;
            case PoolKind.Thermal: Thermal = pool; break;
            default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown pool.");
        }
    }

    /// <summary>False once HP reaches 0 (§3.8).</summary>
    public bool IsAlive => Hp > 0;

    /// <summary>Base armor class (shown in the UI); see <see cref="ArmorClassAgainst"/> for an attack.</summary>
    public int ArmorClass => Definition.ArmorClass;

    /// <summary>Max HP: base + Resilience (spec §3.2).</summary>
    public int MaxHp { get; }

    /// <summary>The unit's attributes.</summary>
    public Attributes Attributes => Definition.Attributes;

    /// <summary>Added to every attack roll: Finesse.</summary>
    public int AttackBonus => Attributes.Finesse;

    /// <summary>Added to every damage roll: Might.</summary>
    public int DamageBonus => Attributes.Might;

    /// <summary>
    /// AC against an attack of <paramref name="delivery"/>: base + Might / 2 against melee, + Finesse / 2 against ranged
    /// (spec §3.2), + condition bonuses for that delivery (Ice Armor: +2 against melee).
    /// </summary>
    public int ArmorClassAgainst(Delivery delivery)
    {
        var points = delivery == Delivery.Melee ? Attributes.Might : Attributes.Finesse;
        return ArmorClass + (points / _attributeRules.PointsPerArmor) + ConditionRules.ArmorBonus(_conditions, delivery);
    }

    /// <summary>Extra turns on conditions this unit causes: Intellect / 2.</summary>
    public int ConditionTurnBonus => Attributes.Intellect / _attributeRules.PointsPerConditionTurn;

    /// <summary>Abilities usable now: the equipped weapon's, then innate ones, then known spells.</summary>
    public IReadOnlyList<AbilityDefinition> Abilities =>
        (EquippedWeapon?.Abilities ?? []).Concat(Definition.InnateAbilities).Concat(Definition.KnownSpells).ToList();

    /// <summary>The usable ability with <paramref name="id"/>, or null.</summary>
    public AbilityDefinition? FindAbility(AbilityId id) => Abilities.FirstOrDefault(a => a.Id == id);

    /// <summary>Adds <paramref name="condition"/>, or replaces the one with the same id in place.</summary>
    internal void SetCondition(ActiveCondition condition)
    {
        var index = _conditions.FindIndex(c => c.Definition.Id == condition.Definition.Id);
        if (index >= 0)
        {
            _conditions[index] = condition;
        }
        else
        {
            _conditions.Add(condition);
        }
    }

    /// <summary>Removes the condition <paramref name="conditionId"/> if present.</summary>
    internal void RemoveCondition(string conditionId) => _conditions.RemoveAll(c => c.Definition.Id == conditionId);
}
