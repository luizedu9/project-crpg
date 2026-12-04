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
    private readonly RulesConfig _rules;
    private readonly IReadOnlyList<GridPos>? _objectCells;
    private readonly Dictionary<string, int> _stock = [];
    private readonly int _thermalMin;
    private readonly int _thermalMax;

    /// <summary>
    /// Creates a unit at <paramref name="position"/>. An object may span <paramref name="cells"/> (its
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
        _rules = rules;
        MaxHp = definition.MaxHp + (a.Resilience * _attributeRules.HpPerResilience);
        var maxMana = definition.MaxMana + (a.Intellect * _attributeRules.ManaPerIntellect);
        var thermal = a.Resilience * _attributeRules.ThermalPerResilience;
        var start = definition.BattleObject?.StartThermal ?? 0;
        Mana = ResourcePool.Create(0, maxMana, maxMana);
        Kinetic = ResourcePool.Create(0, magic.KineticMax + (a.Might * _attributeRules.KineticPerMight), 0);
        Thermal = ResourcePool.Create(
            Math.Min(magic.ThermalMin - thermal, start), Math.Max(magic.ThermalMax + thermal, start), start);
        _thermalMin = magic.ThermalMin - thermal;
        _thermalMax = magic.ThermalMax + thermal;
        _objectCells = definition.IsObject ? cells ?? [position] : null;
        Id = id;
        Definition = definition;
        Faction = faction;
        Position = position;
        Home = position;
        Hp = MaxHp;
        Inventory = new Inventory(definition.Items, definition.StartingEquipment, definition.Gold);
        RefreshGear();
        foreach (var offer in definition.Shop)
        {
            _stock[offer.Id] = offer.Stock;
        }
    }

    /// <summary>Battle identity.</summary>
    public UnitId Id { get; }

    /// <summary>Content this unit was created from.</summary>
    public UnitDefinition Definition { get; }

    /// <summary>Side the unit fights for.</summary>
    public Faction Faction { get; }

    /// <summary>
    /// Where the unit looks (Rulebook §18): set at placement, then the direction of its last walking step.
    /// </summary>
    public Facing Facing { get; internal set; } = Facing.East;

    /// <summary>The cell it was placed on: a patrol never leaves <see cref="PatrolRadius"/> of it (Rulebook §18).</summary>
    public GridPos Home { get; }

    /// <summary>How far (octagonal) it may wander from <see cref="Home"/> on patrol outside combat; 0 = stands still.</summary>
    public int PatrolRadius { get; internal init; }

    /// <summary>
    /// Lying in ambush (Rulebook §18): not shown, and its vision cone not drawn, until it joins a combat. It sees and
    /// spots like any enemy.
    /// </summary>
    public bool IsHidden { get; internal set; }

    /// <summary>
    /// A hero in stealth outside combat (Rulebook §18): it joins a combat only when an enemy sees it (or once it leaves
    /// stealth within the combat range). Set by <c>SneakCommand</c>; joining a combat clears it.
    /// </summary>
    public bool IsSneaking { get; internal set; }

    /// <summary>World ticks until its next patrol action; negative = not rolled yet.</summary>
    internal int PatrolCountdown { get; set; } = -1;

    /// <summary>Current cell (the single source of truth for the unit's location).</summary>
    public GridPos Position { get; internal set; }

    /// <summary>Every cell the unit occupies: its position, or all the cells of an object (a Cryo Barrier).</summary>
    public IReadOnlyList<GridPos> Cells => _objectCells ?? [Position];

    /// <summary>True for objects (no turns, no side; Rulebook §12.4).</summary>
    public bool IsObject => Definition.IsObject;

    /// <summary>
    /// A neutral character (Rulebook §18): a <see cref="Faction.Neutral"/> creature, not an object — a vendor or a
    /// townsperson. It never joins a combat, takes no turns and can't be targeted.
    /// </summary>
    public bool IsNeutralCharacter => Faction == Faction.Neutral && !IsObject;

    /// <summary>A neutral character with something to sell (Rulebook §8.7).</summary>
    public bool IsVendor => IsNeutralCharacter && Definition.Shop.Count > 0;

    /// <summary>How many of <paramref name="itemId"/> this vendor has left (0 when it doesn't sell it).</summary>
    public int StockOf(string itemId) => _stock.GetValueOrDefault(itemId);

    /// <summary>Takes one of <paramref name="itemId"/> from the vendor's stock; returns what is left.</summary>
    internal int SellOne(string itemId) => --_stock[itemId];

    /// <summary>True when the unit stands on (or, for an object, covers) <paramref name="cell"/>.</summary>
    public bool Occupies(GridPos cell) => _objectCells?.Contains(cell) ?? Position == cell;

    /// <summary>Total experience (Rulebook §3.4); heroes gain it when enemies are defeated. Starts at 0.</summary>
    public int Xp { get; internal set; }

    /// <summary>The level <see cref="Xp"/> gives (1 … 12, Rulebook §3.4).</summary>
    public int Level => _rules.Levels.LevelFor(Xp);

    /// <summary>The total XP the next level needs; null at the highest level.</summary>
    public int? XpForNextLevel => _rules.Levels.XpForNextLevel(Level);

    /// <summary>Current hit points, never below 0.</summary>
    public int Hp { get; internal set; }

    /// <summary>Resources for the current turn; <see cref="TurnResources.None"/> outside its turn.</summary>
    public TurnResources Resources { get; internal set; }

    /// <summary>
    /// The reaction (Rulebook §6.2): one per round — an opportunity attack or a reaction spell. Available at the start of the
    /// battle, spent by using it (declining keeps it), refreshed at the start of the unit's own turn; it lasts past that turn.
    /// </summary>
    public bool HasReaction { get; internal set; } = true;

    /// <summary>
    /// The unit may react now: it has its reaction and no condition forbids reacting (Arrested). Opportunity attacks and
    /// reaction spells both need it.
    /// </summary>
    public bool CanReact => HasReaction && ConditionRules.AllowsReactions(_conditions);

    /// <summary>Bag and equipment (Rulebook §8).</summary>
    public Inventory Inventory { get; }

    /// <summary>The weapon in the right hand; null when unarmed.</summary>
    public WeaponDefinition? EquippedWeapon => Inventory.Weapon;

    /// <summary>The stack in the Ammunition slot; null when empty.</summary>
    public ItemStack? EquippedAmmunition => Inventory.Ammunition;

    /// <summary>Mana pool (Rulebook §4.4); starts full.</summary>
    public ResourcePool Mana { get; internal set; }

    /// <summary>Kinetic pool (Rulebook §9.3); starts at 0.</summary>
    public ResourcePool Kinetic { get; internal set; }

    /// <summary>Thermal pool (Rulebook §9.5); negative = cold, positive = hot; starts at 0.</summary>
    public ResourcePool Thermal { get; internal set; }

    /// <summary>
    /// Applies the equipped gear's pool changes (Rulebook §8.9): the Thermal limit is 6 + Resilience + worn gear; a lower
    /// limit clamps Thermal, with no overload. Called after every equipment change; objects keep their own range.
    /// </summary>
    internal void RefreshGear()
    {
        if (IsObject)
        {
            return;
        }

        var bonus = Inventory.Gear.ThermalLimit;
        Thermal = ResourcePool.Create(_thermalMin - bonus, _thermalMax + bonus, Thermal.Value);
    }

    /// <summary>Conditions on the unit now (e.g. Overheated), in the order they were first applied.</summary>
    public IReadOnlyList<ActiveCondition> Conditions => _conditions;

    /// <summary>True when the unit has the condition <paramref name="conditionId"/>.</summary>
    public bool HasCondition(string conditionId) => _conditions.Any(c => c.Definition.Id == conditionId);

    /// <summary>Whether the unit ignores ground states now (Buoyant, Levitated; Rulebook §4.1). Objects always do.</summary>
    public bool IgnoresGroundStates => IsObject || ConditionRules.IgnoresGroundStates(_conditions);

    /// <summary>
    /// What entering rubble multiplies this unit's step cost by: <paramref name="multiplier"/>
    /// (<c>TerrainRules.RubbleCostMultiplier</c>), or 1 with Rubble Immunity (Rulebook §4.9).
    /// </summary>
    public int RubbleMultiplier(int multiplier) => Definition.RubbleImmunity ? 1 : multiplier;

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

    /// <summary>Standing: false once HP reaches 0 (Rulebook §3.3) — defeated, Downed or Unconscious.</summary>
    public bool IsAlive => Hp > 0;

    /// <summary>
    /// A hero at 0 HP that is still on the board (Rulebook §3.3): it keeps its cell, items and place in the turn order, takes
    /// no actions, can be hit and healed, and can't be shoved or pulled. Set and cleared by the engine.
    /// </summary>
    public bool IsDowned { get; internal set; }

    /// <summary>
    /// A hero whose Bleeding ran out (Rulebook §3.3): it lies on its cell (still occupying it) with its items, takes no turns
    /// and can't be targeted or hurt; only a Rousing Draught used outside combat gets it up.
    /// </summary>
    public bool IsUnconscious { get; internal set; }

    /// <summary>A Downed hero's countdown to Unconscious (Rulebook §3.3): −1 at its turn start (unless stabilized) and per hit.</summary>
    public int Bleeding { get; internal set; }

    /// <summary>A Downed hero someone stabilized (Rulebook §3.3): its Bleeding no longer drops at its turn start.</summary>
    public bool IsStabilized { get; internal set; }

    /// <summary>On the board: standing, or Downed. Present units occupy their cell, take turns and are hit by attacks and areas.</summary>
    public bool IsPresent => IsAlive || IsDowned;

    /// <summary>Occupies its cell (<c>UnitAt</c>): present, or an Unconscious hero lying there (Rulebook §3.3).</summary>
    public bool IsOnBoard => IsPresent || IsUnconscious;

    /// <summary>
    /// Cells a shove, pull or slide moves it (Rulebook §4.4): none while Downed (Rulebook §3.3), otherwise
    /// <see cref="ConditionRules.ModifyForcedMovement"/>.
    /// </summary>
    public int ForcedMovement(int cells) => IsDowned ? 0 : ConditionRules.ModifyForcedMovement(_conditions, cells);

    /// <summary>
    /// Base Defense (shown in the UI; Rulebook §3.2, §8.8): the definition's unarmored Defense (10 + natural armor) + the
    /// equipped armor and shield. See <see cref="CurrentDefense"/> for an attack.
    /// </summary>
    public int Defense => Definition.Defense + Inventory.Gear.Defense;

    /// <summary>Max HP: base + Resilience (Rulebook §3).</summary>
    public int MaxHp { get; }

    /// <summary>The unit's attributes.</summary>
    public Attributes Attributes => Definition.Attributes;

    /// <summary>What <paramref name="ability"/> adds to its d20 (Rulebook §2.2): Finesse, Intellect, or 0 (no roll).</summary>
    public int AttackBonusFor(AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        return ability.Attack switch
        {
            AttackAttribute.Finesse => Attributes.Finesse,
            AttackAttribute.Intellect => Attributes.Intellect,
            _ => 0,
        };
    }

    /// <summary>
    /// Added to every damage roll that adds Might (Rulebook §2.3): Might, plus an Elite's flat bonus (Rulebook §19).
    /// Healing adds <see cref="Attributes"/>' Might only.
    /// </summary>
    public int DamageBonus => Attributes.Might + Definition.FlatDamageBonus;

    /// <summary>
    /// Stride (Rulebook §3.2): base + Finesse + heavy gear's penalty (Rulebook §8.8), never below 0; points per Stride
    /// action before conditions.
    /// </summary>
    public int Stride =>
        Math.Max(0, Definition.Stride + (Attributes.Finesse * _attributeRules.StridePerFinesse) + Inventory.Gear.Stride);

    /// <summary>
    /// Current Defense against an attack (Rulebook §2.2; one value, melee or ranged): base, + the highest bonus — a
    /// condition's (Stoneskin) or <paramref name="reactionBonus"/> (Deflect, Bulwark, Cryo Shell) — since bonuses don't
    /// stack, + every penalty (Corroded).
    /// </summary>
    public int CurrentDefense(int reactionBonus = 0) =>
        Defense
        + Math.Max(ConditionRules.DefenseBonus(_conditions), reactionBonus)
        + ConditionRules.DefensePenalty(_conditions);

    /// <summary>
    /// Movement points one Stride action gives now (Rulebook §4.3): Stride after conditions (Arrested halves it), plus
    /// Surge's bonus this turn.
    /// </summary>
    public int StridePerToken => ConditionRules.ModifyStride(_conditions, Stride) + Resources.StrideBonus;

    /// <summary>
    /// Action tokens <paramref name="ability"/> costs now (Rulebook §5.2): a weapon, unarmed or natural attack costs
    /// <c>RulesConfig.BasicAttackTokens</c> the first time this turn and <c>ExtraAttackTokens</c> after; a spell its
    /// own <see cref="AbilityDefinition.Tokens"/>; a reaction none.
    /// </summary>
    public int TokenCost(AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        return ability.IsReaction ? 0
            : ability.IsAttack ? Resources.WeaponAttacks == 0 ? _rules.BasicAttackTokens : _rules.ExtraAttackTokens
            : ability.Tokens;
    }

    /// <summary>
    /// Abilities usable now: the equipped weapon's, then innate ones, then the unarmed Strike while the right hand is empty
    /// (Rulebook §8.1; not objects), then known spells, then a hero's aid abilities (Stabilize, Administer; Rulebook §3.3).
    /// </summary>
    public IReadOnlyList<AbilityDefinition> Abilities =>
        (EquippedWeapon?.Abilities ?? []).Concat(Definition.InnateAbilities).Concat(Unarmed).Concat(Definition.KnownSpells)
            .Concat(Aid).ToList();

    /// <summary>True for a hero: a player-faction character (not an object). Only heroes go Downed (Rulebook §3.3).</summary>
    public bool IsHero => Faction == Faction.Player && !IsObject;

    /// <summary>The aid abilities every hero has (Rulebook §3.3); none for others or units that never act.</summary>
    private IEnumerable<AbilityDefinition> Aid =>
        IsHero && !Definition.NeverActs ? [_rules.Stabilize, _rules.Administer] : [];

    /// <summary>
    /// The unarmed Strike (<c>RulesConfig.UnarmedStrike</c>) when no weapon is equipped (Rulebook §8.1); none for objects,
    /// units that never act (Training Constructs) or a unit with an ability of its id.
    /// </summary>
    private IEnumerable<AbilityDefinition> Unarmed =>
        IsObject || Definition.NeverActs || EquippedWeapon is not null || Definition.AllAbilities.Any(a => a.Id == _rules.UnarmedStrike.Id)
            ? []
            : [_rules.UnarmedStrike];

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

    /// <summary>The vendor's stock left, by item id (Rulebook §8.7); empty for others.</summary>
    internal IReadOnlyDictionary<string, int> Stock => _stock;

    /// <summary>A saved game's conditions and stock (PROJECT_SPEC §4.11): replaces the conditions, sets each stock.</summary>
    internal void Restore(IEnumerable<ActiveCondition> conditions, IReadOnlyDictionary<string, int> stock)
    {
        _conditions.Clear();
        _conditions.AddRange(conditions);
        foreach (var (item, left) in stock)
        {
            _stock[item] = left;
        }
    }
}
