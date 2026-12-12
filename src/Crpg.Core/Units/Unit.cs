using Crpg.Core.Abilities;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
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
    private readonly int _heatMax;
    private readonly int _baseMaxHp;
    private readonly int _baseMaxMana;

    /// <summary>
    /// Creates a unit at <paramref name="position"/>. An object may span <paramref name="cells"/> (its
    /// <paramref name="position"/> is the first).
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
        _baseMaxHp = definition.MaxHp + (a.Resilience * _attributeRules.HpPerResilience);
        _baseMaxMana = definition.MaxMana + (a.Intellect * _attributeRules.ManaPerIntellect);
        Definition = definition; // Level (and so MaxMana, MaxHp) reads it
        Faction = faction;
        Mana = ResourcePool.Create(0, MaxMana, MaxMana);
        Kinetic = ResourcePool.Create(0, magic.KineticMax + (a.Might * _attributeRules.KineticPerMight), 0);
        _heatMax = magic.HeatMax + (a.Resilience * _attributeRules.HeatPerResilience);
        Heat = ResourcePool.Create(0, _heatMax, 0);
        Catalyst = ResourcePool.Create(0, magic.ComponentMax, magic.ComponentMax);
        Solvent = ResourcePool.Create(0, magic.ComponentMax, magic.ComponentMax);
        Precipitate = ResourcePool.Create(0, magic.ComponentMax, magic.ComponentMax);
        _objectCells = definition.IsObject ? cells ?? [position] : null;
        Id = id;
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

    /// <summary>Every cell the unit occupies: its position, or all the cells of an object (a Stone Wall).</summary>
    public IReadOnlyList<GridPos> Cells => _objectCells ?? [Position];

    /// <summary>True for objects (no turns, no side; Rulebook §12).</summary>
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

    /// <summary>
    /// A hero's level is the one its <see cref="Xp"/> gives; any other unit's is its definition's fixed
    /// <see cref="UnitDefinition.Level"/> (1 … 12, Rulebook §3.4).
    /// </summary>
    public int Level => IsHero ? _rules.Levels.LevelFor(Xp) : Definition.Level;

    /// <summary>How many sizes bigger its spell dice are (levels 4, 8, 12; Rulebook §3.4).</summary>
    public int DiceSteps => _rules.Levels.DiceSteps(Level);

    /// <summary><paramref name="dice"/> made <see cref="DiceSteps"/> sizes bigger: a die this unit's spell causes.</summary>
    public DiceExpression SpellDice(DiceExpression dice) => dice.Stepped(DiceSteps, _rules.Levels.SidesPerDiceStep);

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
    /// God mode, a debug cheat (PROJECT_SPEC §4.12): its commands spend no action tokens, its spells take nothing from its
    /// pools or HP (nor a Draw's Charged), and it may cast the same spell more than once a turn.
    /// </summary>
    public bool GodMode { get; internal set; }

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

    /// <summary>
    /// Heat pool (Rulebook §9.5): <c>0 … 7 + Resilience</c> (+ worn gear); cold spells gain it, fire spells spend it; starts
    /// at 0 and never decays. Only meaningful with <see cref="HasPool"/>.
    /// </summary>
    public ResourcePool Heat { get; internal set; }

    /// <summary>Catalyst (Rulebook §9.8): <c>0 … 3</c> (+ gear); starts full. Only meaningful with <see cref="HasPool"/>.</summary>
    public ResourcePool Catalyst { get; internal set; }

    /// <summary>Solvent (Rulebook §9.8): <c>0 … 3</c> (+ gear); starts full. Only meaningful with <see cref="HasPool"/>.</summary>
    public ResourcePool Solvent { get; internal set; }

    /// <summary>Precipitate (Rulebook §9.8): <c>0 … 3</c> (+ gear); starts full. Only meaningful with <see cref="HasPool"/>.</summary>
    public ResourcePool Precipitate { get; internal set; }

    /// <summary>
    /// The component whose maximum worn gear raises (<c>GearBonuses.ComponentMax</c>: Alembic Bracers, chosen when equipped,
    /// Rulebook §8.9); Precipitate until a choice is made.
    /// </summary>
    public PoolKind BoostedComponent { get; internal set; } = PoolKind.Precipitate;

    /// <summary>The three component pools, in order: Catalyst, Solvent, Precipitate (Rulebook §9.8).</summary>
    public static IReadOnlyList<PoolKind> Components { get; } = [PoolKind.Catalyst, PoolKind.Solvent, PoolKind.Precipitate];

    /// <summary>
    /// Applies the equipped gear's pool changes (Rulebook §8.9): the Heat maximum is 7 + Resilience + worn gear, the
    /// <see cref="BoostedComponent"/>'s 3 + worn gear; a lower maximum lowers the pool to it. Called after every equipment
    /// change.
    /// </summary>
    internal void RefreshGear()
    {
        if (IsObject)
        {
            return;
        }

        Heat = ResourcePool.Create(0, _heatMax + Inventory.Gear.HeatMax, Heat.Value);
        foreach (var component in Components)
        {
            var max = _rules.Magic.ComponentMax + (component == BoostedComponent ? Inventory.Gear.ComponentMax : 0);
            SetPool(component, ResourcePool.Create(0, max, Pool(component).Value));
        }
    }

    /// <summary>Fills the three components to their maximum (the start of a combat and its end, Rulebook §9.8).</summary>
    internal void RefillComponents()
    {
        foreach (var component in Components)
        {
            SetPool(component, Pool(component).WithValue(Pool(component).Max));
        }
    }

    /// <summary>Conditions on the unit now (e.g. Overheated), in the order they were first applied.</summary>
    public IReadOnlyList<ActiveCondition> Conditions => _conditions;

    /// <summary>
    /// The effects of every condition it holds, their dice made bigger by each giver's level (Rulebook §3.4): use it
    /// where a condition's dice are rolled.
    /// </summary>
    public IEnumerable<ConditionEffect> SteppedConditionEffects =>
        _conditions.SelectMany(c => c.Effects(_rules.Levels.SidesPerDiceStep));

    /// <summary><paramref name="condition"/>'s effects with its giver's dice steps (Rulebook §3.4).</summary>
    public IEnumerable<ConditionEffect> SteppedEffects(ActiveCondition condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return condition.Effects(_rules.Levels.SidesPerDiceStep);
    }

    /// <summary>True when the unit has the condition <paramref name="conditionId"/>.</summary>
    public bool HasCondition(string conditionId) =>
        _conditions.Any(c => c.Definition.Id == conditionId || c.Definition.CountsAs == conditionId);

    /// <summary>Whether every step it walks costs double now (Slow; Rulebook §4.3).</summary>
    public bool IsSlow => ConditionRules.DoublesMovementCost(_conditions);

    /// <summary>Whether the unit ignores ground states now (Levitated; Rulebook §4.1). Objects always do.</summary>
    public bool IgnoresGroundStates => IsObject || ConditionRules.IgnoresGroundStates(_conditions);

    /// <summary>The pool of <paramref name="kind"/>.</summary>
    public ResourcePool Pool(PoolKind kind) => kind switch
    {
        PoolKind.Mana => Mana,
        PoolKind.Kinetic => Kinetic,
        PoolKind.Heat => Heat,
        PoolKind.Catalyst => Catalyst,
        PoolKind.Solvent => Solvent,
        PoolKind.Precipitate => Precipitate,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown pool."),
    };

    /// <summary>Replaces the pool of <paramref name="kind"/>.</summary>
    internal void SetPool(PoolKind kind, ResourcePool pool)
    {
        switch (kind)
        {
            case PoolKind.Mana: Mana = pool; break;
            case PoolKind.Kinetic: Kinetic = pool; break;
            case PoolKind.Heat: Heat = pool; break;
            case PoolKind.Catalyst: Catalyst = pool; break;
            case PoolKind.Solvent: Solvent = pool; break;
            case PoolKind.Precipitate: Precipitate = pool; break;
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

    /// <summary>
    /// Max HP: base + 3 × Resilience, + <see cref="LevelRules.HpPerLevel"/> for each level after the first
    /// (Rulebook §3.2, §3.4).
    /// </summary>
    public int MaxHp => MaxHpAt(Level);

    /// <summary>
    /// Max Mana: base + 2 × Intellect, + <see cref="LevelRules.ManaPerLevel"/> for each level after the first
    /// (Rulebook §3.2, §3.4). The <see cref="Mana"/> pool's maximum follows it.
    /// </summary>
    public int MaxMana => _baseMaxMana + ((Level - 1) * _rules.Levels.ManaPerLevel);

    /// <summary>The max HP this unit has at <paramref name="level"/>.</summary>
    internal int MaxHpAt(int level) => _baseMaxHp + ((level - 1) * _rules.Levels.HpPerLevel);

    /// <summary>
    /// One level's growth on the current values, after <see cref="Xp"/> has reached it (Rulebook §3.4): HP rises by
    /// <see cref="LevelRules.HpPerLevel"/> (not at 0 HP: a Downed or Unconscious hero stays down), and the Mana pool's
    /// maximum and value by <see cref="LevelRules.ManaPerLevel"/>.
    /// </summary>
    internal void GrowOneLevel()
    {
        if (Hp > 0)
        {
            Hp += _rules.Levels.HpPerLevel;
        }

        var mana = _rules.Levels.ManaPerLevel;
        Mana = ResourcePool.Create(Mana.Min, Mana.Max + mana, Mana.Value + mana);
    }

    /// <summary>
    /// Whether the unit has the pool of <paramref name="kind"/> (Rulebook §9.2): Kinetic only when it knows a Kinetic
    /// or Gravity spell; Heat only when it knows a Thermal or Atmosphere spell; the three components only
    /// when it knows a Chemistry spell (Matter too, in phase 7); Mana always.
    /// </summary>
    public bool HasPool(PoolKind kind) => kind switch
    {
        PoolKind.Kinetic => KnownSpells.Any(s => s.Spell?.School is SpellSchool.Kinetic or SpellSchool.Gravity),
        PoolKind.Heat => KnownSpells.Any(s => s.Spell?.School is SpellSchool.Thermal or SpellSchool.Atmosphere),
        PoolKind.Catalyst or PoolKind.Solvent or PoolKind.Precipitate =>
            KnownSpells.Any(s => s.Spell?.School is SpellSchool.Chemistry or SpellSchool.Matter),
        _ => true,
    };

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
    /// The unit's Resistance to <paramref name="type"/> now (Rulebook §2.3): its own, plus its conditions' modifiers
    /// (Corroded: Fire −3). Negative is a Vulnerability.
    /// </summary>
    public int Resistance(DamageType type) =>
        Definition.Resistances.GetValueOrDefault(type)
        + _conditions.SelectMany(c => c.Definition.Effects.OfType<ResistanceModifier>())
            .Where(m => m.Type == type).Sum(m => m.Amount);

    /// <summary>
    /// Current Defense against an attack (Rulebook §2.2; one value, melee or ranged): base, + the highest bonus — a
    /// condition's (Hardened) or <paramref name="reactionBonus"/> (Deflect) — since bonuses don't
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
    public int StridePerToken => StridePerTokenWith(0);

    /// <summary>
    /// <see cref="StridePerToken"/> with <paramref name="adjustment"/> added after conditions (Slipstream's ±2,
    /// <c>Magic.Tailwind</c>; never below 0, nothing while the unit can't Stride).
    /// </summary>
    public int StridePerTokenWith(int adjustment) =>
        ConditionRules.ModifyStride(_conditions, Stride, adjustment) + Resources.StrideBonus;

    /// <summary>
    /// Action tokens <paramref name="ability"/> costs now (Rulebook §5.2): its own <see cref="AbilityDefinition.Tokens"/>
    /// (`◆ ◆` for every attack); a reaction none.
    /// </summary>
    public int TokenCost(AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        return ability.IsReaction ? 0
            : ability.Tokens;
    }

    /// <summary>
    /// Abilities usable now: the equipped weapon's, then innate ones, then the unarmed Strike while the right hand is empty
    /// (Rulebook §8.1; not objects), then known spells, then a hero's aid abilities (Stabilize, Administer; Rulebook §3.3).
    /// </summary>
    public IReadOnlyList<AbilityDefinition> Abilities =>
        (EquippedWeapon?.Abilities ?? []).Concat(Definition.InnateAbilities).Concat(Unarmed).Concat(KnownSpells)
            .Concat(Aid).ToList();

    /// <summary>
    /// The spells it knows now (Rulebook §9.1): a hero, its definition's spells of the tiers its level teaches (a spell
    /// with no tier always); any other unit, every spell its profile lists, whatever the tier. Their dice are
    /// <see cref="DiceSteps"/> sizes bigger (Rulebook §3.4).
    /// </summary>
    public IReadOnlyList<AbilityDefinition> KnownSpells
    {
        get
        {
            var spells = SteppedSpells();
            if (!IsHero)
            {
                return spells;
            }

            var highest = _rules.Levels.HighestTier(Level);
            return spells.Where(s => (s.Spell?.Tier ?? 0) <= highest).ToList();
        }
    }

    private (int Steps, IReadOnlyList<AbilityDefinition> Spells)? _steppedSpells;

    /// <summary>Every spell of the definition with its dice at this unit's <see cref="DiceSteps"/> (cached per step).</summary>
    private IReadOnlyList<AbilityDefinition> SteppedSpells()
    {
        var steps = DiceSteps;
        if (steps == 0)
        {
            return Definition.KnownSpells;
        }

        if (_steppedSpells is not { } cached || cached.Steps != steps)
        {
            var sides = _rules.Levels.SidesPerDiceStep;
            cached = (steps, Definition.KnownSpells.Select(s => s.WithDiceSteps(steps, sides)).ToList());
            _steppedSpells = cached;
        }

        return cached.Spells;
    }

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
