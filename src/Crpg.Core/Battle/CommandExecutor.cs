using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// Applies already-validated commands to <see cref="BattleState"/> and records the events. A command runs as an
/// iterator: when a reaction must be answered (Rulebook §6.1) it stops with <see cref="BattleState.Pending"/> set, and a
/// <see cref="ReactCommand"/> resumes it where it stopped.
/// </summary>
internal sealed class CommandExecutor
{
    private readonly BattleState _state;
    private readonly CommandValidator _validator;
    private readonly IDiceRoller _dice;
    private readonly Reactions _reactions;
    private IEnumerator<PendingReaction>? _running;
    private List<IBattleEvent> _events = [];
    private int _reported;

    internal CommandExecutor(BattleState state, CommandValidator validator, IDiceRoller dice)
    {
        _state = state;
        _validator = validator;
        _dice = dice;
        _reactions = new Reactions(state, dice);
    }

    /// <summary>Answers reactions without pausing when it can (AI units); null = every reaction is asked.</summary>
    internal ReactionPolicy? Policy
    {
        get => _reactions.Policy;
        set => _reactions.Policy = value;
    }

    /// <summary>Rolls initiative and starts round 1 and the first turn.</summary>
    internal IReadOnlyList<IBattleEvent> Start()
    {
        var events = new List<IBattleEvent>();
        if (_state.Mode == BattleMode.Exploration)
        {
            foreach (var enemy in _state.Units.Where(u => u.Faction != Faction.Player))
            {
                enemy.HasReaction = false; // unaware: no reactions until they join a combat
            }

            StartExploring(events);
            return events;
        }

        var order = Rank(TurnOrder.RollScores(_state.Units, _dice, _state.Rules, events));
        _state.SetInitiative(order);
        _state.Phase = BattlePhase.InProgress;
        _state.Round = 1;
        _state.ActiveIndex = 0;
        events.Add(new BattleStarted(order));
        events.Add(new RoundStarted(1));
        StartTurn(events);
        return events;
    }

    /// <summary>
    /// Executes a command that <see cref="CommandValidator"/> accepted — or, for a <see cref="ReactCommand"/>, resumes the
    /// stopped one with that answer. Returns the events since the last stop and the reaction it now waits on, if any.
    /// </summary>
    internal (IReadOnlyList<IBattleEvent> Events, PendingReaction? Pending) Execute(ICommand command)
    {
        if (command is ReactCommand react)
        {
            _reactions.SetAnswer(react);
        }
        else
        {
            _events = [];
            _reported = 0;
            _running = Run(command, _events).GetEnumerator();
        }

        var running = _running ?? throw new InvalidOperationException("No command is waiting on a reaction.");
        var pending = running.MoveNext() ? running.Current : null;
        if (pending is null)
        {
            running.Dispose();
            _running = null;
        }

        _state.Pending = pending;
        _state.PendingGroup = pending is null ? null : _reactions.Waiting;
        var events = _events.Skip(_reported).ToList();
        _reported = _events.Count;
        return (events, pending);
    }

    private IEnumerable<PendingReaction> Run(ICommand command, List<IBattleEvent> events)
    {
        var unit = _state.GetUnit(command.Unit);
        _state.SetActing(unit); // terrain it makes keeps its dice steps (Rulebook §3.4)
        switch (command)
        {
            case MoveCommand move:
                foreach (var pending in Move(unit, move, events))
                {
                    yield return pending;
                }

                break;
            case UseAbilityCommand use:
                foreach (var pending in UseAbility(unit, use, events))
                {
                    yield return pending;
                }

                break;
            case EquipItemCommand equip:
                Equip(unit, equip, events);
                break;
            case UnequipItemCommand unequip:
                PayEquipCost(unit);
                var removed = unit.Inventory.Unequip(unequip.Slot);
                unit.RefreshGear();
                events.Add(new ItemUnequipped(unit.Id, removed.Id, unequip.Slot));
                break;
            case UseItemCommand useItem:
                UseItem(unit, useItem, events);
                break;
            case EndTurnCommand:
                Magic.Weather.EndOfTurn(_state, unit, _dice, events); // Cyclone, Heat Wave, Tempest (Rulebook §13)
                Chemistry.GoOff(_state, unit, _dice, events); // Radiated (Rulebook §7)
                StateOps.TickConditions(_state, unit, events);
                events.Add(new TurnEnded(unit.Id));
                if (_state.Phase == BattlePhase.InProgress)
                {
                    AdvanceTurn(events);
                }

                break;
            case WorldTickCommand tick:
                WorldTick(unit, tick, events);
                break;
            case SneakCommand sneak when unit.IsSneaking != sneak.Sneaking:
                unit.IsSneaking = sneak.Sneaking;
                events.Add(new SneakChanged(unit.Id, sneak.Sneaking));
                break;
            case SneakCommand:
                break;
            case CollectDropCommand collect:
                var drop = _state.Drops.First(d => d.Id == collect.Drop);
                _state.RemoveDrop(drop.Id);
                events.Add(new DropCollected(unit.Id, drop, unit.Inventory.Add(drop.Stack)));
                break;
            case BuyItemCommand buy:
                var vendor = _state.GetUnit(buy.Vendor);
                var offer = vendor.Definition.Shop.First(o => o.Id == buy.ItemId);
                var gold = unit.Inventory.ChangeGold(-offer.Price);
                var stockLeft = vendor.SellOne(offer.Id);
                events.Add(new ItemBought(
                    unit.Id, vendor.Id, offer.Item, offer.Price, gold, unit.Inventory.Add(offer.Item, offer.Quantity),
                    stockLeft, offer.Quantity));
                break;
            case GiveItemCommand give:
                var given = unit.Inventory.Remove(give.ItemId, give.Quantity);
                events.Add(new ItemGiven(
                    unit.Id, give.Recipient, given, _state.GetUnit(give.Recipient).Inventory.Add(given)));
                break;
            case GiveGoldCommand giveGold:
                var recipient = _state.GetUnit(giveGold.Recipient);
                var left = unit.Inventory.ChangeGold(-giveGold.Amount);
                events.Add(new GoldGiven(
                    unit.Id, recipient.Id, giveGold.Amount, left, recipient.Inventory.ChangeGold(giveGold.Amount)));
                break;
            case CheatCommand cheat:
                Cheats.Apply(_state, unit, cheat, events);
                break;
            default:
                throw new ArgumentException($"Unknown command type {command.GetType().Name}.", nameof(command));
        }

        if (command is not EndTurnCommand && _state.Phase == BattlePhase.InProgress && !unit.IsAlive
            && _state.ActiveUnit == unit.Id)
        {
            if (unit.IsDowned)
            {
                Chemistry.GoOff(_state, unit, _dice, events);
                StateOps.TickConditions(_state, unit, events); // a Downed hero's turn still ends normally (Rulebook §3.3)
            }

            events.Add(new TurnEnded(unit.Id)); // defeated or Downed on its own turn (an opportunity attack): the turn ends
            AdvanceTurn(events);
        }

        JoinUnits(events); // units outside the fight that came within its combat range (Rulebook §18)
        EndCombatIfWon(events);
    }

    /// <summary>Remembers each score (for later insertions) and returns the acting order.</summary>
    private IReadOnlyList<UnitId> Rank(IReadOnlyList<InitiativeScore> scores)
    {
        foreach (var score in scores)
        {
            _state.Scores[score.Unit] = score;
        }

        return scores.OrderBy(s => s, InitiativeScore.Order).Select(s => s.Unit).ToList();
    }

    /// <summary>
    /// Units outside the running combat — heroes or enemies — join it now when within the combat range of a unit in it, or
    /// seen / seeing (Rulebook §18): they roll initiative and take their place in the order — one whose place is
    /// still ahead this round acts in it, one whose place has passed acts from the next round (<see cref="CombatJoined"/>).
    /// </summary>
    private void JoinUnits(List<IBattleEvent> events)
    {
        if (_state.Mode != BattleMode.Exploration || _state.Phase != BattlePhase.InProgress)
        {
            return;
        }

        var joiners = ExplorationSteps.Joiners(_state);
        if (joiners.Count == 0)
        {
            return;
        }

        _state.AddCombatants(joiners.Select(u => u.Id));
        foreach (var unit in joiners)
        {
            unit.HasReaction = true;
            unit.IsHidden = false; // an ambusher shows itself (Rulebook §18)
            unit.IsSneaking = false; // joining a combat ends stealth (Rulebook §18)
            unit.RefillComponents(); // every combat starts with full components (Rulebook §9.8)
        }

        var scores = TurnOrder.RollScores(joiners, _dice, _state.Rules, events);
        foreach (var score in scores.OrderBy(s => s, InitiativeScore.Order))
        {
            _state.Scores[score.Unit] = score;
            var order = _state.Initiative.ToList();
            var at = order.FindIndex(id =>
                _state.Scores.TryGetValue(id, out var other) && InitiativeScore.Order.Compare(score, other) < 0);
            at = at < 0 ? order.Count : at;
            order.Insert(at, score.Unit);
            if (at <= _state.ActiveIndex)
            {
                _state.ActiveIndex++; // its place has passed this round: the active unit stays, it acts next round
            }

            _state.SetInitiative(order);
        }

        events.Add(new CombatJoined(joiners.Select(u => u.Id).ToList(), _state.TurnOrder));
    }

    /// <summary>
    /// One world tick (PROJECT_SPEC §4.7, Rulebook §18). Linked: the party led by <paramref name="leader"/> takes one
    /// lockstep step toward the tick's destination (path found again each tick; null = it stands while the followers
    /// close up) in the tick's formation — no points, no gains. Unlinked (solo walks): each listed hero takes one step
    /// of its own. Then the patrols outside combat act. Every unit that moved faces its step (<see cref="UnitsWalked"/>,
    /// then any <see cref="UnitTurned"/>); while exploring, an enemy that now sees a party member starts a combat.
    /// </summary>
    private void WorldTick(Unit leader, WorldTickCommand tick, List<IBattleEvent> events)
    {
        var destination = tick.Destination;
        var before = _state.Units.Where(u => u.IsAlive && !u.IsObject).ToDictionary(u => u.Id, u => u.Position);
        if (tick.Solo is { } solo)
        {
            _state.TrailLeader = null; // the line is broken: linking again starts a new trail
            foreach (var walk in solo)
            {
                ExplorationSteps.SoloStep(_state, _state.GetUnit(walk.Unit), walk.Destination);
            }
        }
        else if (_state.Mode == BattleMode.Exploration && !_state.IsCombatant(leader.Id))
        {
            var trail = _state.Trail; // exploring, or heroes left out of a combat walking (Rulebook §18)
            if (_state.TrailLeader != leader.Id || trail.Count == 0 || trail[^1] != leader.Position)
            {
                trail.Clear(); // a new leader, or the line was broken (a combat): a new trail from here
                trail.Add(leader.Position);
                _state.TrailLeader = leader.Id;
            }

            var next = destination is { } goal && goal != leader.Position
                && ExplorationSteps.Reachable(_state, leader).TryGetPath(goal) is { } path
                    ? path.Cells[1]
                    : (GridPos?)null;
            ExplorationSteps.Tick(_state, ExplorationSteps.Party(_state, leader), next, trail, tick.Formation);
            if (trail.Count > 64)
            {
                trail.RemoveRange(0, trail.Count - 32); // the line only needs its last cells
            }
        }

        var turns = new List<IBattleEvent>();
        ExplorationSteps.Patrol(_state, _dice, turns);
        var walked = new List<UnitPath>();
        foreach (var unit in _state.Units.Where(u => before.TryGetValue(u.Id, out var from) && from != u.Position))
        {
            unit.Facing = FacingSteps.Toward(before[unit.Id], unit.Position);
            walked.Add(new UnitPath(unit.Id, [before[unit.Id], unit.Position]));
        }

        if (walked.Count > 0)
        {
            events.Add(new UnitsWalked(walked));
        }

        events.AddRange(turns);
        if (_state.Phase == BattlePhase.Exploring && ExplorationSteps.FindSpotter(_state) is { } found)
        {
            StartCombat(found.Spotter, found.Seen, events);
        }
    }

    /// <summary>
    /// The party arrives from another map (Rulebook §18; <see cref="BattleEngine.Arrive"/> checked the call): the
    /// incoming units replace this map's heroes, the living take the entry cells (or the nearest free walkable cells),
    /// the line starts a new trail; <see cref="PartyArrived"/>, then the detection check.
    /// </summary>
    internal IReadOnlyList<IBattleEvent> Arrive(IReadOnlyList<Unit> party, IReadOnlyList<GridPos> entry, Facing facing)
    {
        var events = new List<IBattleEvent>();
        var ids = party.Select(u => u.Id).ToHashSet();
        foreach (var hero in party)
        {
            _state.ReplaceUnit(hero);
        }

        var taken = new HashSet<GridPos>();
        bool Free(GridPos cell) => _state.Map.IsWalkable(cell) && !taken.Contains(cell)
            && _state.Units.All(u => !u.IsOnBoard || ids.Contains(u.Id) || !u.Occupies(cell)); // heroes' old cells are stale
        var placed = new List<UnitId>();
        foreach (var hero in party.Where(h => h.IsAlive || h.IsUnconscious)) // the Unconscious are carried along (§3.3)
        {
            var cell = entry.Where(Free).Cast<GridPos?>().FirstOrDefault() ?? NearestFree(entry[0], Free)
                ?? throw new InvalidOperationException("No free cell for the arriving party.");
            hero.Position = cell;
            hero.Facing = facing;
            hero.Resources = TurnResources.None;
            hero.HasReaction = true;
            taken.Add(cell);
            placed.Add(hero.Id);
        }

        _state.Trail.Clear();
        _state.TrailLeader = null;
        events.Add(new PartyArrived(placed));
        if (ExplorationSteps.FindSpotter(_state) is { } found)
        {
            StartCombat(found.Spotter, found.Seen, events);
        }

        return events;
    }

    /// <summary>The free cell closest to <paramref name="from"/> in steps (breadth first, row order among equals).</summary>
    private GridPos? NearestFree(GridPos from, Func<GridPos, bool> free)
    {
        var seen = new HashSet<GridPos> { from };
        var frontier = new Queue<GridPos>([from]);
        while (frontier.TryDequeue(out var cell))
        {
            if (free(cell))
            {
                return cell;
            }

            foreach (var next in TerrainEffects.Neighbours(cell).Where(n => _state.Map.Contains(n) && seen.Add(n)))
            {
                frontier.Enqueue(next);
            }
        }

        return null;
    }

    /// <summary>Enters exploring (PROJECT_SPEC §4.7) and starts a combat at once if an enemy already sees the party.</summary>
    private void StartExploring(List<IBattleEvent> events)
    {
        _state.Phase = BattlePhase.Exploring;
        _state.Round = 0;
        _state.ActiveIndex = 0;
        _state.SetInitiative([]);
        _state.SetCombatants([]);
        events.Add(new ExplorationStarted());
        if (ExplorationSteps.FindSpotter(_state) is { } found)
        {
            StartCombat(found.Spotter, found.Seen, events);
        }
    }

    /// <summary>
    /// <paramref name="spotter"/> saw <paramref name="seen"/> (Rulebook §18): the units its combat range check
    /// reaches roll initiative (no surprise) and round 1 starts; the others stay out.
    /// </summary>
    private void StartCombat(Unit spotter, Unit seen, List<IBattleEvent> events)
    {
        var combatants = ExplorationSteps.Combatants(_state, spotter, seen);
        _state.SetCombatants(combatants.Select(u => u.Id));
        events.Add(new CombatStarted(spotter.Id, seen.Id, combatants.Select(u => u.Id).ToList()));

        foreach (var unit in combatants)
        {
            unit.HasReaction = true;
            unit.RefillComponents(); // every combat starts with full components (Rulebook §9.8)
            unit.IsHidden = false; // an ambusher shows itself (Rulebook §18)
            unit.IsSneaking = false; // joining a combat ends stealth (Rulebook §18)
        }

        _state.Scores.Clear();
        var order = Rank(TurnOrder.RollScores(combatants, _dice, _state.Rules, events));
        _state.SetInitiative(order);
        _state.Phase = BattlePhase.InProgress;
        _state.Round = 1;
        _state.ActiveIndex = 0;
        events.Add(new BattleStarted(order));
        events.Add(new RoundStarted(1));
        StartTurn(events);
    }

    /// <summary>
    /// After each command of an exploration encounter (after the joins): when no enemy in the combat stands, or no hero in
    /// it stands while heroes outside it live, and the battle isn't over, the combat ends (Rulebook §18
    /// Rulebook §18) — the turn stops, per-turn resources clear,
    /// kinetic and Heat go to 0, conditions end and steam clears; then the party explores again.
    /// </summary>
    private void EndCombatIfWon(List<IBattleEvent> events)
    {
        if (_state.Mode != BattleMode.Exploration || _state.Phase != BattlePhase.InProgress)
        {
            return;
        }

        bool Fighting(Faction side) => _state.Units.Any(u =>
            u.IsAlive && !u.IsObject && (u.Faction == Faction.Player) == (side == Faction.Player)
            && _state.IsCombatant(u.Id));
        if (Fighting(Faction.Player) && Fighting(Faction.Enemy))
        {
            return;
        }

        if (_state.ActiveUnit is { } active && _state.GetUnit(active).IsAlive)
        {
            events.Add(new TurnEnded(active));
        }

        var won = !Fighting(Faction.Enemy) && Fighting(Faction.Player);
        events.Add(new CombatEnded());
        foreach (var wall in _state.Units
                     .Where(u => u.IsObject && u.IsAlive && u.Definition.BattleObject?.LastsAfterCombat != true).ToList())
        {
            events.Add(new ObjectMelted(wall.Id)); // objects that don't last fade away (Rulebook §18)
            wall.Hp = 0;
            events.Add(new UnitDefeated(wall.Id));
            TerrainEffects.LeaveTerrain(_state, wall, events);
        }

        TerrainEffects.AfterCombat(_state, events); // steam, Toxic Clouds, darkness and fire clear; ice thaws
        if (won)
        {
            GetUpAfterCombat(events); // Rulebook §3.3
        }
        else
        {
            foreach (var hero in _state.Units.Where(u => u.IsDowned).ToList())
            {
                StateOps.KnockOut(hero, events); // no one left in the fight to help them (Rulebook §3.3)
            }
        }

        foreach (var unit in _state.Units.Where(u => u.IsAlive && !u.IsObject))
        {
            unit.Resources = TurnResources.None;
            unit.HasReaction = unit.Faction == Faction.Player;
            StateOps.SetPool(unit, PoolKind.Kinetic, unit.Kinetic.WithValue(0), ResourceChangeCause.Decay, events);
            StateOps.SetPool(unit, PoolKind.Heat, unit.Heat.WithValue(0), ResourceChangeCause.Decay, events);
            foreach (var component in Unit.Components) // components refill after every combat (Rulebook §9.8)
            {
                StateOps.SetPool(
                    unit, component, unit.Pool(component).WithValue(unit.Pool(component).Max), ResourceChangeCause.Refill,
                    events);
            }

            foreach (var condition in unit.Conditions.ToList())
            {
                unit.RemoveCondition(condition.Definition.Id);
                events.Add(new ConditionRemoved(unit.Id, condition.Definition.Id, condition.Definition.Name));
            }
        }

        if (won)
        {
            RecoverAfterVictory(events);
        }

        StartExploring(events);
    }

    /// <summary>
    /// A combat was won (Rulebook §3.3): every Downed hero gets up on its cell with <c>RulesConfig.GetUpHp</c>. Unconscious
    /// heroes stay down (a Rousing Draught gets them up).
    /// </summary>
    private void GetUpAfterCombat(List<IBattleEvent> events)
    {
        foreach (var hero in _state.Units.Where(u => u.IsHero && u.IsDowned).ToList())
        {
            StateOps.StandUp(hero);
            hero.Hp = _state.Rules.GetUpHp;
            events.Add(new UnitGotUp(hero.Id, hero.Position, hero.Hp));
        }
    }

    /// <summary>
    /// After a victory (Rulebook §18, §9.3): Field Rest — each surviving hero heals 25% of its max HP, rounded up — then
    /// Attunement — each recovers 1 Mana; both capped at the max. Heroes outside the fight count too.
    /// </summary>
    private void RecoverAfterVictory(List<IBattleEvent> events)
    {
        var rules = _state.Rules.Exploration;
        var heroes = _state.Units.Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player).ToList();
        events.Add(new FieldRest());
        foreach (var hero in heroes.Where(h => h.Hp < h.MaxHp))
        {
            var rest = ((hero.MaxHp * rules.FieldRestPercent) + 99) / 100;
            var hpAfter = Math.Min(hero.MaxHp, hero.Hp + rest);
            events.Add(new UnitHealed(hero.Id, hpAfter - hero.Hp, hpAfter));
            hero.Hp = hpAfter;
        }

        foreach (var hero in heroes)
        {
            StateOps.ChangePool(hero, PoolKind.Mana, rules.AttunementMana, ResourceChangeCause.Attunement, events);
        }
    }

    /// <summary>
    /// Walks the cheapest path. Each opportunity attack it provokes (Rulebook §6.2) interrupts it as the unit leaves the
    /// cell: the walk so far is one <see cref="UnitMoved"/>, then the reactor is asked; if it strikes, a defeated unit
    /// stops there. Each burning cell entered interrupts it the same way and burns the unit (Rulebook §4.9), and so does
    /// each step into the melee reach of an enemy with Jolt (Rulebook §14). Otherwise the rest of the path follows.
    /// </summary>
    private IEnumerable<PendingReaction> Move(Unit unit, MoveCommand move, List<IBattleEvent> events)
    {
        var cells = _validator.Reachable(unit).PathTo(move.Destination).Cells;
        var stride = Magic.Tailwind.StrideOf(_state, unit); // the tailwind where the walk begins (Rulebook §13)
        var start = 0;
        var threats = OpportunityAttacks.Along(_state, unit, cells).GroupBy(t => t.Step).ToDictionary(g => g.Key);
        var burning = Enumerable.Range(1, cells.Count - 1)
            .Where(i => TerrainEffects.Hurts(_state, unit, cells[i], cells[i - 1]));
        var jolts = _reactions.JoltSteps(unit, cells).ToHashSet();
        foreach (var step in threats.Keys.Concat(burning).Concat(jolts).Distinct().Order())
        {
            if (step > 0 && TerrainEffects.Hurts(_state, unit, cells[step], cells[step - 1]))
            {
                // entering a burning or electrified cell or a Heat Wave hurts at once (Rulebook §4.9, §13, §14); a unit
                // that falls stops there
                Walk(unit, cells, start, step, stride, events);
                start = step;
                TerrainEffects.Enter(_state, unit, cells[step], _dice, events, cells[step - 1]);
                if (!unit.IsAlive || _state.Phase == BattlePhase.Ended)
                {
                    yield break;
                }
            }

            if (jolts.Contains(step))
            {
                // into an enemy's melee reach: its Jolt (Rulebook §14); a unit that falls stops there
                Walk(unit, cells, start, step, stride, events);
                start = step;
                foreach (var pending in _reactions.OfferJolt(unit, cells[step - 1], events))
                {
                    yield return pending;
                }

                if (!unit.IsAlive || _state.Phase == BattlePhase.Ended)
                {
                    yield break;
                }
            }

            if (!threats.TryGetValue(step, out var cell))
            {
                continue;
            }

            // every reactor provoked by leaving this cell is asked at once (one group, each may strike)
            var offers = cell
                .Select(t => _state.GetUnit(t.Reactor) is { IsAlive: true, CanReact: true } reactor
                    && reactor.FindAbility(t.Ability) is not null
                        ? new PendingReaction(reactor.Id, t.Ability, ReactionTrigger.OpportunityAttack, unit.Id, unit.Id)
                        : null) // it reacted to something else on the way or fell
                .OfType<PendingReaction>()
                .ToList();
            if (offers.Count == 0)
            {
                continue;
            }

            Walk(unit, cells, start, cell.Key, stride, events);
            start = cell.Key;
            foreach (var pending in _reactions.AskGroup(offers, oneEachAbility: false))
            {
                yield return pending;
            }

            foreach (var offer in _reactions.Taken.ToList())
            {
                var reactor = _state.GetUnit(offer.Reactor);
                if (!reactor.IsAlive || !reactor.CanReact || reactor.FindAbility(offer.Ability) is not { } ability)
                {
                    continue;
                }

                foreach (var pending in OpportunityAttack(reactor, unit, ability, events))
                {
                    yield return pending;
                }

                if (!unit.IsAlive || _state.Phase == BattlePhase.Ended)
                {
                    yield break;
                }
            }
        }

        Walk(unit, cells, start, cells.Count - 1, stride, events);
    }

    /// <summary>
    /// Moves along <paramref name="cells"/> from index <paramref name="from"/> to <paramref name="to"/>, paying each step
    /// from the current Stride action and starting new ones with tokens as needed (Rulebook §4.3,
    /// <see cref="StrideSteps"/>). Each Stride action with a step that doesn't circle an enemy inside its
    /// opportunity-attack reach gives <c>KineticPerStride</c> plus the walker's gear bonus, once (Rulebook §9.4, §8.9; Surge's points don't count).
    /// <paramref name="stride"/>: the points per Stride action, fixed where the walk began (Slipstream, Rulebook §13).
    /// </summary>
    private void Walk(Unit unit, IReadOnlyList<GridPos> cells, int from, int to, int stride, List<IBattleEvent> events)
    {
        if (to <= from)
        {
            return;
        }

        var walked = cells.Skip(from).Take(to - from + 1).ToList();
        var magic = _state.Rules.Magic;
        var walk = StrideSteps.For(
            unit, _state.Map, walked, _state.Rules.Terrain.HeavyGroundCostMultiplier,
            OpportunityAttacks.NotCircling(_state, unit), stride);
        if (walk.Reached != walked.Count - 1)
        {
            throw new InvalidOperationException($"Validated walk of {unit.Id} can't be paid.");
        }

        unit.Position = cells[to];
        unit.Facing = FacingSteps.Toward(cells[to - 1], cells[to]);
        unit.Resources = unit.GodMode // no tokens spent (PROJECT_SPEC §4.12)
            ? walk.After with { Tokens = unit.Resources.Tokens, Restored = unit.Resources.Restored }
            : walk.After;
        events.Add(new UnitMoved(unit.Id, walked, walk.Cost));
        var perStride = magic.KineticPerStride + unit.Inventory.Gear.KineticPerStride; // Momentum Greaves (Rulebook §8.9)
        StateOps.GainKinetic(_state, unit, walk.KineticStrides * perStride, events);
        TerrainEffects.AfterWalk(_state, unit, walked, events); // wet cells soak the walker (Rulebook §4.9)
    }

    /// <summary>
    /// <paramref name="reactor"/> spends its reaction to strike <paramref name="mover"/> with a melee attack, rolled
    /// like any weapon attack (Rulebook §5).
    /// </summary>
    private IEnumerable<PendingReaction> OpportunityAttack(
        Unit reactor, Unit mover, AbilityDefinition ability, List<IBattleEvent> events)
    {
        reactor.HasReaction = false;
        events.Add(new OpportunityAttackMade(reactor.Id, mover.Id, ability.Id));
        events.Add(new AbilityUsed(reactor.Id, ability.Id, mover.Position, ability.VisualId, ability.Source));
        Light.BreakVeil(reactor, ability, [mover], events); // an attack ends Veiled (Rulebook §15)
        return WeaponAttack(reactor, mover, ability, ammunition: null, events);
    }

    /// <summary>
    /// End of the round (Rulebook §5.4), after the last turn and before <see cref="RoundStarted"/>.
    /// </summary>
    private void EndOfRound(List<IBattleEvent> events)
    {
        _state.SetActing(null); // a round end is nobody's action: terrain it makes has base dice
        if (_state.Phase != BattlePhase.Ended)
        {
            Magic.Electricity.StrikeOrbs(_state, _dice, events); // Ball Lightning strikes before anything ages
        }

        if (_state.Phase != BattlePhase.Ended)
        {
            Magic.Weather.EndOfRound(_state, events); // Heat Wave parches (Rulebook §5.4, §13)
        }

        if (_state.Phase != BattlePhase.Ended)
        {
            Magic.Gravity.DrawWells(_state, _dice, events); // Gravity Wells draw their units one cell (Rulebook §5.4)
        }

        if (_state.Phase != BattlePhase.Ended)
        {
            Magic.Orbit.DrawLinks(_state, _dice, events); // Orbit Locks draw their pairs together (Rulebook §11)
        }

        if (_state.Phase != BattlePhase.Ended)
        {
            Magic.Weather.DrawCyclones(_state, _dice, events); // so do Cyclones (Rulebook §13)
        }

        if (_state.Phase != BattlePhase.Ended)
        {
            TerrainEffects.EndOfRound(_state, events); // ice, fire, steam, Toxic Clouds, darkness and electrified cells age
        }
    }

    /// <summary>
    /// An aid ability on a Downed ally (Rulebook §3.3, validated): Stabilize stops its Bleeding; Administer uses the user's
    /// biggest Vitality Salve on it (<see cref="BiggestSalve"/>) — the ally heals and gets up.
    /// </summary>
    private void Aid(Unit user, AbilityDefinition ability, Unit ally, List<IBattleEvent> events)
    {
        if (ability.Aid == AidKind.Stabilize)
        {
            ally.IsStabilized = true;
            events.Add(new UnitStabilized(user.Id, ally.Id));
            return;
        }

        var salve = BiggestSalve(user) ?? throw new InvalidOperationException("Validated Administer has no salve.");
        var remaining = user.Inventory.ConsumeFromBag(salve.Id);
        events.Add(new ItemUsed(user.Id, salve.Id, remaining));
        foreach (var heal in salve.Effects.OfType<HealEffect>())
        {
            var dice = new DiceExpression( // a Vitality Salve adds the user's Might (Rulebook §8.4)
                heal.Amount.Count, heal.Amount.Sides, heal.Amount.Bonus + user.Attributes.Might);
            var amount = RollEvents.Roll(user.Id, RollPurpose.Healing, dice, _dice, events);
            var hpAfter = Math.Min(ally.MaxHp, ally.Hp + Math.Max(0, amount));
            events.Add(new UnitHealed(ally.Id, hpAfter - ally.Hp, hpAfter));
            ally.Hp = hpAfter;
        }

        StateOps.GetUpIfHealed(ally, events);
    }

    /// <summary>
    /// The Vitality Salve Administer uses (Rulebook §3.3): the one in <paramref name="user"/>'s bag that heals the most
    /// (highest roll; ties by id), or null when it carries none.
    /// </summary>
    internal static ConsumableDefinition? BiggestSalve(Unit user) =>
        user.Inventory.Bag.Select(s => s.Item).OfType<ConsumableDefinition>()
            .Where(c => c.Effects.OfType<HealEffect>().Any())
            .OrderByDescending(c => c.Effects.OfType<HealEffect>().Sum(h => h.Amount.Max))
            .ThenBy(c => c.Id, StringComparer.Ordinal)
            .FirstOrDefault();

    private void Equip(Unit unit, EquipItemCommand equip, List<IBattleEvent> events)
    {
        var inventory = unit.Inventory;
        var stack = inventory.FindInBag(equip.ItemId)
            ?? throw new InvalidOperationException($"Validated item '{equip.ItemId}' is missing.");
        var slot = inventory.SlotFor(stack.Item, equip.Slot)
            ?? throw new InvalidOperationException($"Validated item '{equip.ItemId}' has no slot.");
        PayEquipCost(unit);
        foreach (var displaced in inventory.Equip(stack.Id, slot))
        {
            events.Add(new ItemUnequipped(unit.Id, displaced.Stack.Id, displaced.Slot));
        }

        if (equip.Component is { } component)
        {
            unit.BoostedComponent = component; // Alembic Bracers: the component chosen when equipped (Rulebook §8.9)
        }

        unit.RefreshGear();
        events.Add(new ItemEquipped(unit.Id, stack.Id, slot));
    }

    /// <summary>
    /// A consumable (Rulebook §8.4): pays its cost (free while exploring), spends one from the bag, then applies its
    /// effects to the user (dice rolled — a salve adds Might — capped at max mana / max HP; a playstyle consumable's kinetic,
    /// Heat or condition). A Rousing Draught gets its
    /// Unconscious target up with <c>RulesConfig.GetUpHp</c> instead (Rulebook §3.3).
    /// </summary>
    private void UseItem(Unit unit, UseItemCommand use, List<IBattleEvent> events)
    {
        var item = (ConsumableDefinition)(unit.Inventory.FindInBag(use.ItemId)?.Item
            ?? throw new InvalidOperationException($"Validated item '{use.ItemId}' is missing."));
        if (_state.Phase != BattlePhase.Exploring && !unit.GodMode)
        {
            unit.Resources = unit.Resources with { Tokens = unit.Resources.Tokens - item.Cost.Tokens };
        }

        var remaining = unit.Inventory.ConsumeFromBag(item.Id);
        events.Add(new ItemUsed(unit.Id, item.Id, remaining));
        foreach (var effect in item.Effects)
        {
            switch (effect)
            {
                case RestoreManaEffect restore:
                    var mana = RollEvents.Roll(unit.Id, RollPurpose.ManaRestore, restore.Mana, _dice, events);
                    StateOps.ChangePool(unit, PoolKind.Mana, mana, ResourceChangeCause.Item, events);
                    break;
                case HealEffect heal:
                    var amount = new DiceExpression( // a Vitality Salve adds Might (Rulebook §8.4)
                        heal.Amount.Count, heal.Amount.Sides, heal.Amount.Bonus + unit.Attributes.Might);
                    var healed = RollEvents.Roll(unit.Id, RollPurpose.Healing, amount, _dice, events);
                    var hpAfter = Math.Min(unit.MaxHp, unit.Hp + healed);
                    events.Add(new UnitHealed(unit.Id, hpAfter - unit.Hp, hpAfter));
                    unit.Hp = hpAfter;
                    break;
                case GainKineticEffect kinetic:
                    StateOps.GainKinetic(_state, unit, kinetic.Amount, events); // a gain: may make it Charged (§9.4)
                    break;
                case TemperEffect temper:
                    StateOps.GainHeat(unit, temper.Amount, events, ResourceChangeCause.Item); // a gain (§9.5)
                    break;
                case GainConditionEffect gain: // as if cast on itself: its own clock (Rulebook §7)
                    StateOps.ApplyCondition(_state, unit, _state.Rules.Conditions.Get(gain.ConditionId), unit, events);
                    break;
                case RouseEffect:
                    var fallen = _state.GetUnit(use.Target
                        ?? throw new InvalidOperationException("Validated rousing has no target."));
                    StateOps.StandUp(fallen);
                    fallen.Hp = _state.Rules.GetUpHp;
                    events.Add(new UnitGotUp(fallen.Id, fallen.Position, fallen.Hp));
                    break;
                default:
                    throw new InvalidOperationException($"Unknown consumable effect {effect.GetType().Name}.");
            }
        }
    }

    /// <summary>Pays the equip cost (Rulebook §8.1); free while exploring, and in god mode (PROJECT_SPEC §4.12).</summary>
    private void PayEquipCost(Unit unit) => unit.Resources = _state.Phase == BattlePhase.Exploring || unit.GodMode
        ? unit.Resources
        : unit.Resources with { Tokens = unit.Resources.Tokens - _state.Rules.EquipTokenCost };

    /// <summary>
    /// Spends what the ability uses up (Rulebook §8, PROJECT_SPEC §5), hit or miss: a thrown weapon leaves the right hand and
    /// the inventory; an ammunition user spends one from the Ammunition slot. Returns the ammunition spent, if any.
    /// </summary>
    private static AmmunitionDefinition? SpendItems(Unit user, AbilityDefinition ability, List<IBattleEvent> events)
    {
        var inventory = user.Inventory;
        if (ability.ConsumesWeapon && inventory.Weapon is { } weapon && weapon.Abilities.Contains(ability))
        {
            var left = inventory.Consume(EquipmentSlot.RightHand);
            events.Add(new ItemConsumed(user.Id, weapon.Id, EquipmentSlot.RightHand, left));
        }

        if (inventory.AmmunitionFor(ability.Ammunition) is not { } ammo)
        {
            return null;
        }

        var remaining = inventory.Consume(EquipmentSlot.Ammunition);
        events.Add(new ItemConsumed(user.Id, ammo.Id, EquipmentSlot.Ammunition, remaining));
        return ammo;
    }

    private IEnumerable<PendingReaction> UseAbility(Unit user, UseAbilityCommand use, List<IBattleEvent> events)
    {
        var ability = user.FindAbility(use.Ability)
            ?? throw new InvalidOperationException($"Validated ability '{use.Ability}' is missing.");
        var tokens = user.GodMode ? 0 : user.TokenCost(ability); // god mode (PROJECT_SPEC §4.12)
        var restored = ability.IsAttack ? Math.Min(user.Resources.Restored, tokens) : 0; // Haste (Rulebook §10)
        user.Resources = user.Resources with
        {
            Tokens = user.Resources.Tokens - tokens,
            Restored = user.Resources.Restored - restored,
            AttackRestored = restored > 0,
            WeaponAttacks = user.Resources.WeaponAttacks + (ability.IsAttack ? 1 : 0),
        };
        if (ability.IsSpell && _state.Phase != BattlePhase.Exploring)
        {
            user.Resources = user.Resources.WithCast(ability.Id); // once per turn (Rulebook §9.2)
        }
        // a ray is drawn to its far end, past the clicked cell (Lightning Bolt, Rulebook §4.7)
        var shown = ability.Spell?.Area is Magic.RayArea ray
            && ray.Cells(_state.AreaMapFor(ability), user.Position, use.Target) is { Count: > 0 } rayCells
            ? rayCells[^1]
            : use.Target;
        events.Add(new AbilityUsed(user.Id, ability.Id, shown, ability.VisualId, ability.Source,
            ability.Spell is { SecondTarget: true } ? use.SecondTarget : null)); // Forked Spark: both at once
        var affected = ability.Spell?.Area is { } area
            ? area.Cells(_state.AreaMapFor(ability), user.Position, use.Target).Select(_state.UnitAt)
            : [_state.UnitAt(use.Target), use.SecondTarget is { } other ? _state.UnitAt(other) : null];
        Light.BreakVeil(user, ability, affected.OfType<Unit>().Distinct().ToList(), events); // Rulebook §15
        var ammunition = SpendItems(user, ability, events);
        ChargedWeapon.Spend(_state, user, ability, events); // the Electric Wand's charge (Rulebook §8)

        if (ability.IsAid)
        {
            Aid(user, ability, _state.UnitAt(use.Target)!, events);
            yield break;
        }

        if (ability.IsSpell)
        {
            foreach (var pending in SpellExecutor.Cast(
                _state, _reactions, user, ability, use.Target, _state.UnitAt(use.Target), _dice, events, ammunition,
                use.SecondTarget is { } second ? _state.UnitAt(second) : null, use.Chosen, use.Option))
            {
                yield return pending;
            }

            yield break;
        }

        if (!ability.IsAttack || _state.UnitAt(use.Target) is not { } target)
        {
            yield break;
        }

        if (target.IsObject)
        {
            HitObject(user, target, ability, ammunition, events);
            yield break;
        }

        foreach (var pending in WeaponAttack(user, target, ability, ammunition, events))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// A weapon or innate attack on a unit: to-hit roll (with its reactions: Deflect), kinetic whatever the outcome,
    /// damage on a hit (reduced if Braced, for melee), Searing Weapon, Frost Tip, ammunition and venom effects, then Cryo
    /// Snap after a melee attack (Rulebook §6.1, window 3), defeats.
    /// </summary>
    private IEnumerable<PendingReaction> WeaponAttack(
        Unit user, Unit target, AbilityDefinition ability, AmmunitionDefinition? ammunition, List<IBattleEvent> events)
    {
        var armor = target.CurrentDefense();
        var attack = new AttackResult();
        _reactions.BeginAttack(); // no Equivalence from an earlier cast covers this one (Rulebook §17)
        var venom = Chemistry.CoatWeapon(user, ability, events); // Venom Coating is used up, whatever the roll (§16)
        foreach (var pending in _reactions.RollAttack(user, target, ability, armor, attack, events))
        {
            yield return pending;
        }

        var roll = attack.Roll;
        if (!roll.Landed)
        {
            if (!user.Resources.AttackRestored && _state.Phase != BattlePhase.Ended && user.IsAlive)
            {
                StateOps.GainKinetic(_state, user, WeaponKinetic(ability), events); // a Miss gains it too (§8.2)
            }

            yield break;
        }

        if (!roll.Graze && venom.Count > 0)
        {
            foreach (var pending in _reactions.OfferEquivalence(user, target, events))
            {
                yield return pending; // Equivalence (Rulebook §17): the poison would go back to the attacker
            }
        }

        if (!user.Resources.AttackRestored)
        {
            StateOps.GainKinetic(_state, user, WeaponKinetic(ability), events); // none if Haste paid (§10)
        }
        var extra = new List<DiceExpression>();
        if (ammunition?.BonusDamage is { } shot)
        {
            extra.Add(shot);
        }

        extra.AddRange(attack.ExtraDice);
        var rolled = RollEvents.Damage(
            user, target, RollPurpose.Damage, ability.Damage, roll.Outcome, extra, 0, ability.DamageType,
            _dice, _state.Rules, events);
        var damage = _reactions.Reflect(user, target, rolled, ability.DamageType, events); // Equivalence (§17)
        var melee = ability.Delivery == Delivery.Melee;
        foreach (var pending in _reactions.TakeDamage(user, target, damage, ability.DamageType, melee, events))
        {
            yield return pending;
        }

        Sear(user, target, roll.Outcome, events); // Searing Weapon (Rulebook §12)
        _reactions.ApplyOnHit(attack, target, events); // Frost Tip
        if (ammunition is not null && target.IsAlive)
        {
            ApplyOnHit(user, target, ammunition, roll.Outcome, events);
        }

        foreach (var conditionId in roll.Graze ? Array.Empty<string>() : venom) // a Graze never poisons (Rulebook §2.2)
        {
            if (!target.IsAlive || _state.Phase == BattlePhase.Ended)
            {
                break;
            }

            if (_reactions.IsEquivalent(target, user))
            {
                // Equivalence (Rulebook §17): the attacker receives it instead
                StateOps.ApplyCondition(_state, user, _state.Rules.Conditions.Get(conditionId), user, events);
                continue;
            }

            StateOps.ApplyCondition(_state, target, _state.Rules.Conditions.Get(conditionId), user, events);
        }

        if (melee)
        {
            foreach (var pending in _reactions.OfferCryoSnap(user, target, damage, events))
            {
                yield return pending;
            }
        }

        StateOps.ResolveDefeats(_state, [target], events);
        foreach (var pending in _reactions.OfferAfterEffects(events))
        {
            yield return pending; // Reactive Salve, once the attack has resolved (Rulebook §6.1)
        }
    }

    /// <summary>
    /// Searing Weapon (Rulebook §12): while <paramref name="user"/> holds a <see cref="WeaponHeat"/>, a weapon Hit or
    /// Critical (not a Graze) deals its extra Fire (no Might; doubled on a Critical), then a heating effect on the target.
    /// </summary>
    private void Sear(Unit user, Unit target, RollOutcome outcome, List<IBattleEvent> events)
    {
        if (outcome is not (RollOutcome.Hit or RollOutcome.Critical))
        {
            return;
        }

        foreach (var heat in user.SteppedConditionEffects.OfType<WeaponHeat>().ToList())
        {
            if (!target.IsAlive || _state.Phase == BattlePhase.Ended)
            {
                return;
            }

            var fire = RollEvents.Damage(
                user, target, RollPurpose.Damage, heat.Damage, outcome, [], -user.DamageBonus, DamageType.Fire, _dice,
                _state.Rules, events);
            StateOps.Damage(target, fire, DamageType.Fire, events);
            if (target.IsAlive)
            {
                Temperature.Heat(_state, target, user, _dice, events);
            }
        }
    }

    /// <summary>
    /// Kinetic a weapon attack on a unit earns (Rulebook §8.2): melee +4, ranged +2, whatever the outcome.
    /// </summary>
    private int WeaponKinetic(AbilityDefinition ability) =>
        ability.Delivery == Delivery.Melee ? _state.Rules.Magic.KineticMelee : _state.Rules.Magic.KineticRanged;

    /// <summary>
    /// A weapon attack on an object (Rulebook §12): it can't dodge, so no roll (never critical) and no
    /// kinetic for the attacker; the damage, Searing Weapon's Fire and the ammunition's on-hit effects apply (objects have
    /// no temperature, so no heating or chilling effect).
    /// </summary>
    private void HitObject(
        Unit user, Unit target, AbilityDefinition ability, AmmunitionDefinition? ammunition, List<IBattleEvent> events)
    {
        var shot = new AttackResult();
        Chemistry.CoatWeapon(user, ability, events); // used up on the object: objects aren't poisoned
        Reactions.LoadShot(user, ability, shot, events); // Frost Tip is used up
        var rolled = RollEvents.Damage(
            user, target, RollPurpose.Damage, ability.Damage, RollOutcome.Hit, ammunition?.BonusDamage,
            ability.DamageType, _dice, _state.Rules, events);
        var damage = rolled;
        StateOps.Damage(target, damage, ability.DamageType, events);
        Sear(user, target, RollOutcome.Hit, events);
        _reactions.ApplyOnHit(shot, target, events, RollOutcome.Hit);
        if (ammunition is not null && target.IsAlive)
        {
            ApplyOnHit(user, target, ammunition, RollOutcome.Hit, events);
        }

        StateOps.ResolveDefeats(_state, [target], events);
    }

    /// <summary>
    /// The ammunition's on-hit effects, after the damage (Rulebook §8.3); the shooter causes them. Thermite Arrow: a heating
    /// effect on a Hit or Critical, nothing extra on a Graze.
    /// </summary>
    private void ApplyOnHit(
        Unit user, Unit target, AmmunitionDefinition ammunition, RollOutcome outcome, List<IBattleEvent> events)
    {
        foreach (var effect in ammunition.OnHit)
        {
            switch (effect)
            {
                case HeatingEffect when outcome is RollOutcome.Hit or RollOutcome.Critical:
                    Temperature.Heat(_state, target, user, _dice, events);
                    break;
                case HeatingEffect:
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Ammunition '{ammunition.Id}' has an unsupported on-hit effect {effect.GetType().Name}.");
            }
        }
    }

    private void AdvanceTurn(List<IBattleEvent> events)
    {
        var active = _state.GetUnit(_state.Initiative[_state.ActiveIndex]);
        active.Resources = TurnResources.None;
        var count = _state.Initiative.Count;
        for (var step = 1; step <= count; step++)
        {
            if (_state.ActiveIndex + step == count)
            {
                EndOfRound(events);
                if (_state.Phase == BattlePhase.Ended)
                {
                    return; // the battle is over: no new round
                }

                _state.Round++;
                events.Add(new RoundStarted(_state.Round));
            }

            var index = (_state.ActiveIndex + step) % count;
            if (_state.GetUnit(_state.Initiative[index]).IsPresent)
            {
                _state.ActiveIndex = index;
                StartTurn(events);
                return;
            }
        }

        throw new InvalidOperationException("No living unit to take the next turn.");
    }

    /// <summary>
    /// Starts the active unit's turn (Rulebook §5.3). A Downed hero (Rulebook §3.3) suffers its start-of-turn effects, then
    /// bleeds; if it is still Downed its turn ends at once (condition countdown). A unit no longer standing
    /// ends its turn.
    /// </summary>
    private void StartTurn(List<IBattleEvent> events)
    {
        var unit = _state.GetUnit(_state.Initiative[_state.ActiveIndex]);
        var downed = unit.IsDowned;
        unit.Resources = downed ? TurnResources.None : TurnResources.ForTurnStart(_state.Rules.TokensPerTurn);
        unit.HasReaction = true;
        events.Add(new TurnStarted(unit.Id));
        var effects = unit.Conditions.SelectMany(c => c.Definition.Effects).ToList();
        var stunned = effects.OfType<TokenLoss>().Sum(t => t.Tokens) - effects.OfType<TokenGain>().Sum(t => t.Tokens);
        if (stunned != 0 && !downed)
        {
            // Stunned (Rulebook §7): one fewer action token this turn; Boosted: one more
            var left = Math.Max(0, unit.Resources.Tokens - stunned);
            unit.Resources = unit.Resources with { Tokens = left, TurnTokens = left };
        }

        StateOps.EndAtTurnStart(unit, events); // Braced ends (Rulebook §7)
        Chemistry.StartOfTurn(_state, unit, _dice, events); // Poisoned first (Rulebook §5.3)
        if (unit.IsPresent && _state.Phase == BattlePhase.InProgress)
        {
            TerrainEffects.StartOfTurn(_state, unit, _dice, events); // water, steam, fire (Rulebook §5.3)
        }

        if (downed && _state.Phase == BattlePhase.InProgress)
        {
            StateOps.Bleed(_state, unit, events); // Rulebook §3.3
        }

        if (unit.IsAlive || _state.Phase != BattlePhase.InProgress)
        {
            return;
        }

        if (unit.IsDowned)
        {
            Chemistry.GoOff(_state, unit, _dice, events);
            StateOps.TickConditions(_state, unit, events);
        }

        events.Add(new TurnEnded(unit.Id)); // Downed, or burnt or poisoned down at its turn start
        AdvanceTurn(events);
    }
}
