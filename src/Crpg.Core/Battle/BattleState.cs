using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Mutable battle state; the only holder of game facts. Mutated only by <see cref="BattleEngine"/>.</summary>
internal sealed class BattleState : IReadOnlyBattleState
{
    private readonly List<Unit> _units;
    private readonly Dictionary<UnitId, Unit> _byId;
    private readonly GridMap _terrain;
    private GridMap _meleeMap;
    private string _meleeMapKey = "";
    private List<UnitId> _initiative = [];
    private GridMap _map;
    private string _mapKey = "";
    private GridMap _soundMap;
    private string _soundMapKey = "";
    private HashSet<UnitId> _combatants = [];
    private readonly List<Drop> _drops = [];
    private int _nextDropId = 1;

    internal BattleState(BattleSetup setup)
    {
        SetupValidator.Validate(setup);
        _terrain = setup.Map;
        _map = setup.Map;
        _meleeMap = setup.Map;
        _soundMap = setup.Map;
        Rules = setup.Rules ?? RulesConfig.Default;
        Mode = setup.Mode;
        Campaign = setup.Campaign;
        _units = setup.Units
            .Select(p => new Unit(p.Id, p.Definition, p.Faction, p.Position, Rules)
            {
                Facing = p.Facing,
                PatrolRadius = p.PatrolRadius,
                IsHidden = p.Hidden,
            })
            .ToList();
        _byId = _units.ToDictionary(u => u.Id);
        foreach (var hero in setup.HeroLevel > 1 ? _units.Where(u => u.IsHero) : [])
        {
            hero.Xp = Rules.Levels.Thresholds[setup.HeroLevel - 1]; // Rulebook §3.4
            for (var level = 2; level <= setup.HeroLevel; level++)
            {
                hero.GrowOneLevel();
            }
        }

        foreach (var cell in setup.Water ?? [])
        {
            Ground.Add(cell, GroundState.Water);
        }

        foreach (var (cell, state) in setup.Ground ?? [])
        {
            Ground.Add(cell, state, TerrainEffects.RoundsFor(this, state));
        }

        foreach (var (cell, effect) in setup.AreaEffects ?? [])
        {
            AreaEffects.Add(cell, effect, TerrainEffects.RoundsFor(this, effect));
        }
    }

    /// <summary>The ground states on the map (Rulebook §4.9).</summary>
    public TerrainLayer<GroundState> Ground { get; } = new();

    /// <summary>
    /// The unit whose action runs now (null: none, e.g. a round end): terrain it makes records its dice steps
    /// (<see cref="TerrainLayer{TKind}.CurrentDiceSteps"/>, Rulebook §3.4).
    /// </summary>
    internal void SetActing(Unit? unit)
    {
        Ground.CurrentDiceSteps = unit?.DiceSteps ?? 0;
        AreaEffects.CurrentDiceSteps = unit?.DiceSteps ?? 0;
    }

    /// <summary>The area effects on the map (Rulebook §4.9).</summary>
    public TerrainLayer<AreaEffect> AreaEffects { get; } = new();

    public BattleMode Mode { get; }

    public bool Campaign { get; }

    /// <summary>
    /// Puts <paramref name="unit"/> in the place of the unit with its id (the party arriving from another map,
    /// Rulebook §18): same list position, so placement order is kept.
    /// </summary>
    internal void ReplaceUnit(Unit unit)
    {
        var index = _units.FindIndex(u => u.Id == unit.Id);
        _units[index] = unit;
        _byId[unit.Id] = unit;
    }

    public IReadOnlyList<Drop> Drops => _drops;

    /// <summary>Puts <paramref name="stack"/> on <paramref name="cell"/> as a new drop of <paramref name="from"/>.</summary>
    internal Drop AddDrop(GridPos cell, UnitId from, Items.ItemStack stack)
    {
        var drop = new Drop(_nextDropId++, cell, from, stack);
        _drops.Add(drop);
        return drop;
    }

    /// <summary>Takes the drop <paramref name="id"/> off the ground.</summary>
    internal void RemoveDrop(int id) => _drops.RemoveAll(d => d.Id == id);

    /// <summary>The id the next drop gets.</summary>
    internal int NextDropId => _nextDropId;

    /// <summary>A saved game's drops (PROJECT_SPEC §4.11): replaces them; the next drop gets <paramref name="nextId"/>.</summary>
    internal void RestoreDrops(IEnumerable<Drop> drops, int nextId)
    {
        _drops.Clear();
        _drops.AddRange(drops);
        _nextDropId = nextId;
    }

    /// <summary>The units of the running combat (exploration; empty while exploring).</summary>
    internal IReadOnlyCollection<UnitId> Combatants => _combatants;

    /// <summary>
    /// A battle: every unit fights. Exploration (Rulebook §18): only the units of the running combat; nobody
    /// while exploring.
    /// </summary>
    public bool IsCombatant(UnitId id) => Mode == BattleMode.Battle || _combatants.Contains(id);

    internal void SetCombatants(IEnumerable<UnitId> ids) => _combatants = [.. ids];

    /// <summary>The initiative rolls of the running combat, by unit (to place units that join, Rulebook §18).</summary>
    internal Dictionary<UnitId, InitiativeScore> Scores { get; } = [];

    /// <summary>
    /// Burning cells set by a spell that limits how often it burns a unit (Flame Line, Rulebook §12): the cast's line
    /// number and its limit, by cell. Forgotten when the cell stops burning.
    /// </summary>
    internal Dictionary<GridPos, (int Line, int MaxBurns)> FireLines { get; } = [];

    /// <summary>How many times each unit took the burning effect from each line of <see cref="FireLines"/>.</summary>
    internal Dictionary<(int Line, UnitId Unit), int> LineBurns { get; } = [];

    /// <summary>The number the next limited fire gets.</summary>
    internal int NextFireLine { get; set; } = 1;

    /// <summary>
    /// Electrified cells (Rulebook §14): the Electrify that made each (its number) and its damage. Forgotten when the
    /// cell stops being electrified.
    /// </summary>
    internal Dictionary<GridPos, (int Field, Dice.DiceExpression Damage)> ElectricFields { get; } = [];

    /// <summary>The units each Electrify already shocked (at most once each).</summary>
    internal HashSet<(int Field, UnitId Unit)> FieldShocks { get; } = [];

    /// <summary>The number the next Electrify gets.</summary>
    internal int NextField { get; set; } = 1;

    /// <summary>Ball Lightning orbs by cell (Rulebook §14): their caster and spell; the strikes left are the cell's rounds.</summary>
    internal Dictionary<GridPos, (UnitId Caster, Abilities.AbilityId Spell)> Orbs { get; } = [];

    /// <summary>
    /// Gravity Well cells (Rulebook §11): the centre each one draws toward. Forgotten when the cell stops being a well.
    /// </summary>
    internal Dictionary<GridPos, GridPos> Wells { get; } = [];

    /// <summary>
    /// Slipstream cells (Rulebook §13): the side whose tailwind it is. Forgotten when the cell stops being one.
    /// </summary>
    internal Dictionary<GridPos, Units.Faction> Tailwinds { get; } = [];

    /// <summary>
    /// Warp Field cells (Rulebook §11): the side whose field it is. Forgotten when the cell stops being one.
    /// </summary>
    internal Dictionary<GridPos, Units.Faction> Warps { get; } = [];

    /// <summary>Orbit Lock's links (Rulebook §11), oldest first.</summary>
    internal List<Magic.OrbitLink> Orbits { get; } = [];

    /// <summary>
    /// Weather zone cells (Rulebook §13): the centre of the zone each one belongs to, by cell and kind
    /// (<see cref="Magic.WeatherCentre"/>). Forgotten when the cell stops holding its zone.
    /// </summary>
    internal Dictionary<(GridPos Cell, AreaEffect Zone), GridPos> WeatherCentres { get; } = [];

    /// <summary>The leader's cells while exploring, oldest first: the line walks them (PROJECT_SPEC §4.7).</summary>
    internal List<GridPos> Trail { get; } = [];

    /// <summary>The leader <see cref="Trail"/> belongs to; another leader starts a new trail.</summary>
    internal UnitId? TrailLeader { get; set; }

    internal void AddCombatants(IEnumerable<UnitId> ids) => _combatants.UnionWith(ids);

    /// <summary>
    /// The map as it is now: the terrain, with every cell of a living object turned into a wall (not walkable, blocks
    /// sight; Rulebook §4.8), steam blocking sight, oil flagged (Rulebook §4.9).
    /// </summary>
    public GridMap Map
    {
        get
        {
            var key = Key(withSight: true);
            if (key != _mapKey)
            {
                _map = Derive(withSight: true);
                _mapKey = key;
            }

            return _map;
        }
    }

    /// <summary>
    /// The map melee reach uses: like <see cref="Map"/> but steam blocks nothing — they hide what is far, not
    /// what is beside you (Rulebook §4.9).
    /// </summary>
    public GridMap MeleeMap
    {
        get
        {
            var key = Key(withSight: false);
            if (key != _meleeMapKey)
            {
                _meleeMap = Derive(withSight: false);
                _meleeMapKey = key;
            }

            return _meleeMap;
        }
    }

    public GridMap MapFor(Delivery delivery) => delivery == Delivery.Melee ? MeleeMap : Map;

    /// <summary>
    /// The map sound uses (Rulebook §15): like <see cref="MeleeMap"/> but nothing blocks sight — walls don't shelter
    /// a sound spell's area.
    /// </summary>
    public GridMap SoundMap
    {
        get
        {
            var key = Key(withSight: false);
            if (key != _soundMapKey)
            {
                var melee = MeleeMap;
                var cells = new List<CellFlags>(melee.Width * melee.Height);
                for (var y = 0; y < melee.Height; y++)
                {
                    for (var x = 0; x < melee.Width; x++)
                    {
                        cells.Add(melee.GetFlags(new GridPos(x, y)) & ~CellFlags.BlocksSight);
                    }
                }

                _soundMap = new GridMap(melee.Width, melee.Height, cells);
                _soundMapKey = key;
            }

            return _soundMap;
        }
    }

    /// <summary>
    /// The map <paramref name="ability"/>'s area and sight use: <see cref="SoundMap"/> for a sound spell (Rulebook §15),
    /// otherwise its delivery's (<see cref="MapFor(Delivery)"/>).
    /// </summary>
    public GridMap MapFor(AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        return ability.Spell is { Sound: true } ? SoundMap : MapFor(ability.Delivery);
    }

    /// <summary>
    /// The map <paramref name="ability"/>'s area spreads on (Rulebook §4.7): walls and objects shelter, steam doesn't
    /// (<see cref="MeleeMap"/>); nothing shelters from a sound spell (<see cref="SoundMap"/>, Rulebook §15).
    /// </summary>
    public GridMap AreaMapFor(AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        return ability.Spell is { Sound: true } ? SoundMap : MeleeMap;
    }

    public RulesConfig Rules { get; }

    public IReadOnlyList<GridPos> Water => Ground.CellsWith(GroundState.Water);

    public IReadOnlyList<GridPos> Steam => AreaEffects.CellsWith(AreaEffect.Steam);

    public IReadOnlyList<Unit> Units => _units;

    public IReadOnlyList<UnitId> TurnOrder => _initiative.Where(id => _byId[id].IsPresent).ToList();

    public int Round { get; internal set; }

    public BattlePhase Phase { get; internal set; }

    public UnitId? ActiveUnit => Phase == BattlePhase.InProgress ? _initiative[ActiveIndex] : null;

    public Faction? Winner { get; internal set; }

    /// <summary>The reaction the running command waits on (Rulebook §6.1); null when no command is stopped.</summary>
    internal PendingReaction? Pending { get; set; }

    /// <summary>Every reaction offered at the moment the running command waits on (Rulebook §6.1); null when none.</summary>
    internal ReactionGroup? PendingGroup { get; set; }

    /// <summary>Full initiative order including defeated units (defeated ones are skipped when advancing).</summary>
    internal IReadOnlyList<UnitId> Initiative => _initiative;

    /// <summary>Index into <see cref="Initiative"/> of the active unit.</summary>
    internal int ActiveIndex { get; set; }

    public Unit GetUnit(UnitId id) =>
        FindUnit(id) ?? throw new KeyNotFoundException($"No unit '{id}' in this battle.");

    public Unit? FindUnit(UnitId id) => _byId.GetValueOrDefault(id);

    public Unit? UnitAt(GridPos cell) => _units.FirstOrDefault(u => u.IsOnBoard && u.Occupies(cell));

    public bool IsWet(GridPos cell) => Ground.Has(cell, GroundState.Water);

    public bool IsDark(GridPos cell) =>
        AreaEffects.Has(cell, AreaEffect.Darkness)
        && !Ground.CellsWith(GroundState.Burning)
            .Any(b => Octagonal.Distance(b, cell) <= Rules.Terrain.BurningLightRadius);

    /// <summary>Makes <paramref name="cell"/> wet; false when it already was (Rulebook §4.9).</summary>
    internal bool AddWater(GridPos cell) => Ground.Add(cell, GroundState.Water);

    /// <summary>Dries <paramref name="cell"/>; false when it was dry.</summary>
    internal bool RemoveWater(GridPos cell) => Ground.Remove(cell, GroundState.Water);

    /// <summary>
    /// Steam on <paramref name="cell"/> for <see cref="TerrainRules.SteamRounds"/> round ends (Rulebook §4.9); steam
    /// already there is refreshed. False when it was already there.
    /// </summary>
    internal bool AddSteam(GridPos cell) => AreaEffects.Add(cell, AreaEffect.Steam, Rules.Terrain.SteamRounds);

    /// <summary>Clears the steam on <paramref name="cell"/>; false when there was none.</summary>
    internal bool RemoveSteam(GridPos cell) => AreaEffects.Remove(cell, AreaEffect.Steam);

    internal void SetInitiative(IReadOnlyList<UnitId> order) => _initiative = order.ToList();

    /// <summary>Adds an object created during the battle; it never joins the initiative.</summary>
    internal void AddObject(Unit unit)
    {
        _units.Add(unit);
        _byId.Add(unit.Id, unit);
    }

    /// <summary>A fresh unit id for a new object of content <paramref name="contentId"/>: <c>stone_wall_1</c>, <c>stone_wall_2</c>, ….</summary>
    internal UnitId NextObjectId(string contentId)
    {
        for (var n = 1; ; n++)
        {
            var id = new UnitId($"{contentId}_{n}");
            if (!_byId.ContainsKey(id))
            {
                return id;
            }
        }
    }

    private string Key(bool withSight) =>
        string.Join(";", _units.Where(u => u.IsObject && u.IsAlive).SelectMany(u => u.Cells)) + "|" + Ground.Version
        + (withSight ? "|" + AreaEffects.Version : "");

    private GridMap Derive(bool withSight)
    {
        var walls = _units.Where(u => u.IsObject && u.IsAlive).SelectMany(u => u.Cells).ToHashSet();
        var cells = new List<CellFlags>(_terrain.Width * _terrain.Height);
        for (var y = 0; y < _terrain.Height; y++)
        {
            for (var x = 0; x < _terrain.Width; x++)
            {
                var cell = new GridPos(x, y);
                var flags = _terrain.GetFlags(cell);
                if (walls.Contains(cell))
                {
                    flags = CellFlags.BlocksSight;
                }
                else
                {
                    if (withSight && AreaEffects.Has(cell, AreaEffect.Steam))
                    {
                        flags |= CellFlags.BlocksSight;
                    }

                    if (withSight && AreaEffects.Has(cell, AreaEffect.Cyclone))
                    {
                        flags |= CellFlags.HeavyGround; // Cyclone (Rulebook §13): double movement for everyone
                    }

                    if (Ground.Has(cell, GroundState.Oil))
                    {
                        flags |= CellFlags.Slippery;
                    }
                }

                cells.Add(flags);
            }
        }

        return new GridMap(_terrain.Width, _terrain.Height, cells);
    }
}
