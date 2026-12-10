using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Executes a validated spell after <c>AbilityUsed</c> (PROJECT_SPEC §4.5): pays the energy cost, rolls a d20 vs Defense against
/// an enemy target (a miss skips the effects), applies the effects in order until the battle ends, and finally resolves
/// defeats. It is an iterator: it yields when a reaction must be answered (<see cref="Reactions"/>).
/// </summary>
internal static class SpellExecutor
{
    /// <summary>
    /// Runs <paramref name="ability"/>'s spell from <paramref name="caster"/> at <paramref name="target"/> (the unit on
    /// <paramref name="cell"/>, if any; a wall spell raises its wall on <paramref name="cell"/>'s side instead);
    /// <paramref name="ammunition"/> is what the cast spent (Fling), whose bonus dice join each damage effect's roll.
    /// </summary>
    internal static IEnumerable<PendingReaction> Cast(
        BattleState state,
        Reactions reactions,
        Unit caster,
        AbilityDefinition ability,
        GridPos cell,
        Unit? target,
        IDiceRoller dice,
        List<IBattleEvent> events,
        AmmunitionDefinition? ammunition = null,
        Unit? second = null,
        IReadOnlyList<GridPos>? chosen = null,
        GridPos? destination = null,
        string? option = null)
    {
        return Resolve(
            state, reactions, caster, ability, cell, target, dice, events, ammunition, second, chosen ?? [], destination,
            option);
    }

    private static IEnumerable<PendingReaction> Resolve(
        BattleState state,
        Reactions reactions,
        Unit caster,
        AbilityDefinition ability,
        GridPos cell,
        Unit? target,
        IDiceRoller dice,
        List<IBattleEvent> events,
        AmmunitionDefinition? ammunition,
        Unit? second,
        IReadOnlyList<GridPos> chosen,
        GridPos? destination,
        string? option)
    {
        var spell = ability.Spell ?? throw new InvalidOperationException($"Spell '{ability.Id}' has no spell data.");
        reactions.BeginCast(); // an Anchor holds its group for one cast (Rulebook §11)
        // the Charged units the caster picked first; a Waves Draw also from its own area (Rulebook §15)
        var plan = spell.PlanCost(caster, state, chosen, target, Waves.AreaUnits(state, ability, caster, cell));
        if (!plan.IsAffordable)
        {
            throw new InvalidOperationException($"Validated spell '{ability.Id}' cost is unaffordable: {plan.Reason}.");
        }

        StateOps.PayCost(state, caster, plan, events);
        var grounded = new List<Unit>(); // their grounding heats wait for the spell's last jump (Rulebook §9.7)
        if (spell.SpendsTargetCondition && spell.TargetCondition is { } spent && target is not null
            && target.Conditions.FirstOrDefault(c => c.Definition.Id == spent) is { } held)
        {
            target.RemoveCondition(spent); // Flare: the target's Charged is part of the cost (Rulebook §15)
            events.Add(new ConditionRemoved(target.Id, held.Definition.Id, held.Definition.Name));
        }

        // Waves (Rulebook §15): Shroud darkens its area; no roll
        var board = spell.Area is { } boardArea
            && (spell.Effects.Any(e => e is DarknessEffect or OilEffect or ToxicCloudEffect or ElectrifyEffect
                    or CondenseEffect or BurnCellsEffect { BurnsNow: true })
                || ZoneOnly(spell))
            ? boardArea.Cells(state.AreaMapFor(ability), caster.Position, cell)
            : null;
        if (board is not null && spell.Effects.Any(e => e is DarknessEffect))
        {
            TerrainEffects.AddEffect(state, board, Terrain.AreaEffect.Darkness, events);
        }

        // Chemistry (Rulebook §16): Oil Slick oils its square, Toxic Cloud fills its area; neither rolls
        if (board is not null && spell.Effects.Any(e => e is OilEffect))
        {
            Chemistry.Oil(state, board, events);
        }

        if (board is not null && spell.Effects.Any(e => e is ToxicCloudEffect))
        {
            TerrainEffects.AddEffect(state, board, Terrain.AreaEffect.ToxicCloud, events);
        }

        // Gravity (Rulebook §11): Warp Field makes its zone; Atmosphere (§13): Slipstream its weather; no roll
        if (board is not null && spell.Effects.OfType<ZoneEffect>().FirstOrDefault() is { } boardZone)
        {
            CreateZone(state, board, boardZone, cell, caster.Faction, events);
        }

        // Condense (Rulebook §13): every dry cell of its area becomes wet; no roll
        if (board is not null && spell.Effects.Any(e => e is CondenseEffect))
        {
            var fires = board.Where(c => state.Ground.Has(c, GroundState.Burning)).ToList();
            Water.Add(state, board.Where(c => Water.IsDry(state, c)), GroundChangeCause.Condense, events); // fire: steam
            foreach (var fire in fires)
            {
                TerrainEffects.Extinguish(state, fire, events, GroundChangeCause.Condense); // and the fire goes out
            }

        }

        // Condense (Rulebook §13): a spell with no roll gains its Heat (§9.5)
        if (board is not null)
        {
            foreach (var gain in spell.Effects.OfType<GainHeatEffect>())
            {
                StateOps.GainHeat(caster, gain.Hit, events);
            }
        }

        // Distill (Rulebook §16): the Poisoned, the cloud or the water at the cell gives the caster Solvent; no roll
        var distill = spell.Effects.OfType<DistillEffect>().FirstOrDefault();
        if (distill is not null)
        {
            Chemistry.Distill(state, caster, cell, distill, events);
        }

        // Transmute, Transpose, Solidify, Permute (Rulebook §17): the board or the allies' places change; no roll
        var transmuted = Transmutation.Cast(state, caster, ability, spell, cell, option, chosen, dice, events);

        // Flame Line (Rulebook §12): its cells burn, and the units standing on them take the burning effect at once
        if (board is not null && spell.Effects.OfType<BurnCellsEffect>().FirstOrDefault() is { BurnsNow: true } line)
        {
            var burning = TerrainEffects.SetOnFire(state, board, line.Rounds, line.MaxBurns, events);
            foreach (var unit in burning.Select(state.UnitAt).OfType<Unit>().Distinct().ToList())
            {
                if (state.Phase != BattlePhase.Ended && unit.IsAlive && TerrainEffects.Burns(state, unit, unit.Position))
                {
                    TerrainEffects.Burn(state, unit, unit.Position, dice, events);
                }
            }
        }

        // Electrify (Rulebook §14): its cells and the wet cells connected to them; no roll, units shocked when they enter
        if (board is not null && spell.Effects.OfType<ElectrifyEffect>().FirstOrDefault() is { } electrify)
        {
            Electricity.Electrify(state, board, electrify, events);
        }

        // Ball Lightning (Rulebook §14): an orb on the empty cell, striking at the next round ends
        var orb = spell.Effects.OfType<BallLightningEffect>().FirstOrDefault();
        if (orb is not null)
        {
            Electricity.CreateOrb(state, caster, ability, cell, orb, events);
        }

        // Siphon Heat (Rulebook §12): a Scorched or Overheated unit on the cell, or else the cell's fire; no roll
        var siphon = spell.Effects.OfType<SiphonHeatEffect>().FirstOrDefault();
        if (siphon is not null)
        {
            Siphon(state, caster, cell, siphon, events);
        }

        // Kindle (Rulebook §12) at a cell with no unit: a heating effect on the cell itself, no roll
        var kindled = target is null && ability.TargetRule == TargetRule.Cell && spell.Area is null
            && Temperature.Heats(spell.Effects);
        if (kindled)
        {
            TerrainEffects.Heat(state, [cell], events);
        }

        var cellSpell = board is not null || distill is not null || siphon is not null || kindled
            || orb is not null || transmuted || spell.Effects.Any(e => e is CondenseEffect);

        var direction = cell == caster.Position ? (0, 0) : GridDirection.Snap(caster.Position, cell);
        if (spell.Effects.OfType<FixationEffect>().FirstOrDefault() is { } fixation)
        {
            foreach (var pending in Fixation(state, reactions, caster, ability, fixation, cell, chosen, dice, events))
            {
                yield return pending;
            }
        }
        else if (spell.Effects.Any(e => e is ExchangeEffect))
        {
            foreach (var pending in Exchange(state, reactions, caster, ability, cell, option, chosen, events))
            {
                yield return pending;
            }
        }
        else if (board is null && spell.Area is { } area) // Shroud and the zones touch the board only
        {
            // Rulebook §4.7: every unit on the area's cells (Downed heroes too, §3.3), each resolved like a single
            // target; units that slide go farthest first, so the ones in front don't block them (Rulebook §13)
            var areaCells = area.Cells(state.AreaMapFor(ability), caster.Position, cell); // steam doesn't stop it; sound: walls don't (§15)
            // Wind (Rulebook §13): the gust blows every airborne effect out of the area before the rolls; no roll
            if (spell.Effects.Any(e => e is WindEffect))
            {
                Weather.ClearAir(state, areaCells, events);
            }

            // Rime (Rulebook §13): the area's wet cells freeze first, the caster gains Heat for them; every unit is resolved
            if (spell.Effects.OfType<RimeEffect>().FirstOrDefault() is { } rime)
            {
                var frozen = Water.Freeze(state, areaCells.Where(state.IsWet).ToList(), events);
                StateOps.GainHeat(caster, Math.Min(frozen.Count * rime.HeatPerCell, rime.MaxHeat), events);
            }

            // Vaporize (Rulebook §13): the area's wet and icy cells boil first; only the units on them are scalded
            var boiled = spell.Effects.Any(e => e is VaporizeEffect) ? Boil(state, areaCells, events) : null;
            var slides = spell.Effects.Any(e => e is SlideEffect or PushEffect); // farthest first, so the near ones have room
            var well = spell.Effects.Any(e => e is GravityWellEffect); // drawn to the center (Rulebook §11)
            var pulls = spell.Effects.Any(e => e is PullEffect); // Gravitic Pull: nearest the caster first (Rulebook §11)
            var order = state.Initiative.Select((id, index) => (id, index)).ToDictionary(p => p.id, p => p.index);
            var tally = new HeatTally();
            var shared = new SharedRolls(); // the area's damage is rolled once (Rulebook §4.7)
            var targets = areaCells
                .Select(state.UnitAt)
                .OfType<Unit>()
                .Distinct()
                .Where(u => boiled is null || boiled.Contains(u.Position))
                .Where(u => !spell.SparesCaster || u.Id != caster.Id) // every other unit
                .Where(u => !spell.EnemiesOnly || u.Faction != caster.Faction) // Sweep: every enemy (Rulebook §10)
                .Where(u => !spell.AlliesOnly || u.Faction == caster.Faction) // Panacea: you and allies (Rulebook §16)
                .Where(u => spell.AreaCondition is not { } only || u.HasCondition(only)) // an area condition (e.g. Scorched)
                .Where(u => spell.Conductor is null || Lightning.Conducts(spell, u)) // Grid Collapse: Charged or Wet (§14)
                .OrderByDescending(u => slides ? Octagonal.Distance(caster.Position, u.Position)
                    : well ? Octagonal.Distance(cell, u.Position) : 0)
                .ThenBy(u => pulls ? Octagonal.Distance(caster.Position, u.Position) : 0)
                .ThenBy(u => well ? order.GetValueOrDefault(u.Id, int.MaxValue) : 0) // a well's ties: initiative
                .ToList();
            var spread = spell.Effects.Any(e => e is ChainReactionEffect) // Chain Reaction (Rulebook §16): before the cast
                ? Chemistry.ChemicalStates(state, targets.Where(u => u.Faction != caster.Faction && !u.IsObject))
                : [];
            var fission = spell.Effects.OfType<FissionEffect>().FirstOrDefault(); // Fission (Rulebook §17): before the cast
            var fuel = fission is null ? null
                : targets.ToDictionary(u => u.Id, u => Math.Min(fission.MaxBonus, Transmutation.ChemicalStates(state, u)));
            if (spell.Effects.OfType<FlareEffect>().FirstOrDefault() is { } flare)
            {
                Light.Flare(state, cell, flare, targets, events); // lit (and unveiled) before the rolls (Rulebook §15)
            }

            var casts = new List<CastContext>();
            foreach (var hit in targets.Where(u => u.IsPresent))
            {
                var each = new CastContext(
                    state, reactions, caster, hit, ability, spell, ammunition, KineticSpent(plan), dice, events)
                {
                    IsArea = true,
                    Center = cell,
                    HeatTally = tally,
                    Shared = shared,
                    Grounded = grounded,
                    Spread = spread,
                };
                for (var i = 0; fission is not null && i < fuel![hit.Id]; i++)
                {
                    each.ExtraDice.Add(fission.PerState); // 1d6 per chemical state on it, at most +2d6
                }

                casts.Add(each);
            }

            // slides go away from the caster (Rulebook §4.4), from where the unit stands when its turn comes
            foreach (var pending in ResolveArea(
                casts,
                before: each => each.Direction = each.Target.Position == caster.Position
                    ? (0, 0)
                    : GridDirection.Snap(caster.Position, each.Target.Position),
                after: Ground))
            {
                yield return pending;
            }

            StateOps.ResolveDefeats(state, targets, events);
            foreach (var gain in spell.Effects.OfType<GainHeatEffect>().Where(g => g.Fixed > 0))
            {
                StateOps.GainHeat(caster, gain.Fixed, events); // Endothermic Cone: whatever the rolls (Rulebook §12)
            }

            if (spell.Effects.OfType<ZoneEffect>().FirstOrDefault() is { } areaZone && state.Phase != BattlePhase.Ended)
            {
                CreateZone(state, areaCells, areaZone, cell, caster.Faction, events); // the well, Heat Wave, Tempest stay (§11, §13)
            }

            if (fission is not null && state.Phase != BattlePhase.Ended)
            {
                Transmutation.Consume(state, areaCells, events); // every chemical state in the area, allies' too
            }

            if (spell.Effects.Any(e => e is QuicklimeEffect) && state.Phase != BattlePhase.Ended)
            {
                Chemistry.Slake(state, areaCells, events); // the area's water dries, its oil ignites (Rulebook §16)
            }

            if (Temperature.Heats(spell.Effects) && boiled is null && state.Phase != BattlePhase.Ended)
            {
                // an area of fire, whatever the rolls, ignites the oil in it and thaws its ice; only the chosen wet cells
                // boil (Rulebook §4.9, §12)
                TerrainEffects.HeatWithoutBoiling(state, areaCells, events);
                if (spell.Effects.OfType<ChosenBoilEffect>().Any())
                {
                    Water.Evaporate(state, chosen.Where(state.IsWet).ToList(), events);
                }

                // Inferno (Rulebook §12): after the rolls, every cell in the area burns
                if (spell.Effects.OfType<BurnCellsEffect>().FirstOrDefault() is { BurnsNow: false } fire)
                {
                    TerrainEffects.SetOnFire(state, areaCells, fire.Rounds, fire.MaxBurns, events);
                }
            }
        }
        else if (spell.Effects.OfType<DropEffect>().FirstOrDefault() is { } drop && target is not null)
        {
            // Drop (Rulebook §11): the Levitated target falls; one damage roll for it and its shockwave (§4.7)
            foreach (var pending in Drop(state, reactions, caster, target, ability, spell, drop, dice, events, new SharedRolls()))
            {
                yield return pending;
            }
        }
        else if (spell.Effects.OfType<OrbitLockEffect>().FirstOrDefault() is { } orbit && target is not null
            && second is not null)
        {
            foreach (var pending in OrbitLock(state, reactions, caster, target, second, ability, spell, orbit, dice, events))
            {
                yield return pending;
            }
        }
        else if (spell.SecondTarget && target is not null && second is not null && spell.Conductor is null)
        {
            foreach (var pending in Fork(state, reactions, caster, [target, second], ability, spell, dice, events))
            {
                yield return pending;
            }
        }
        else if (spell.SecondTarget && target is not null && second is not null)
        {
            foreach (var pending in ConduitLine(
                state, reactions, caster, target, second, ability, spell, ammunition, dice, events, grounded))
            {
                yield return pending;
            }
        }
        else if (spell.Effects.OfType<ChargeEffect>().FirstOrDefault() is { } charge)
        {
            foreach (var pending in Charge(state, reactions, caster, ability, spell, charge, cell, plan, dice, events))
            {
                yield return pending;
            }
        }
        else if (spell.Effects.OfType<DashEffect>().FirstOrDefault() is { } dash && target is not null)
        {
            foreach (var pending in Dash(state, reactions, caster, target, ability, spell, dash, plan, dice, events))
            {
                yield return pending;
            }
        }
        else if (!cellSpell && target is not null)
        {
            var cast = new CastContext(
                state, reactions, caster, target, ability, spell, ammunition, KineticSpent(plan), dice, events)
            {
                Direction = direction,
                Destination = destination,
                Grounded = grounded,
            };
            foreach (var pending in Resolve(cast))
            {
                yield return pending;
            }

            var reached = new List<Unit> { target };
            Ground(cast); // Thunderbolt, Paralyze, Arc Discharge's first target (Rulebook §9.7)
            if (cast.Hit && !cast.Graze && spell.Conductor is not null && state.Phase != BattlePhase.Ended)
            {
                foreach (var pending in Chain(cast, reached))
                {
                    yield return pending;
                }
            }

            if (cast.Hit && !cast.Graze && spell.Effects.OfType<BounceEffect>().FirstOrDefault() is { } bounce)
            {
                foreach (var pending in Bounce(cast, bounce, reached))
                {
                    yield return pending;
                }
            }

            if (cast.Hit)
            {
                StateOps.ResolveDefeats(state, reached, events);
            }
        }

        HeatGrounded(state, caster, grounded, dice, events);
        // Bend Light and Shroud make the caster Charged, hit or miss (Rulebook §15)
        if (spell.CasterCondition is { } gained && state.Phase != BattlePhase.Ended && caster.IsAlive)
        {
            StateOps.ApplyCondition(state, caster, state.Rules.Conditions.Get(gained), caster, events);
        }

        foreach (var pending in reactions.OfferAfterEffects(events))
        {
            yield return pending; // Reactive Salve, once the spell has resolved (Rulebook §6.1)
        }
    }

    /// <summary>
    /// Whether <paramref name="caster"/>'s spell rolls against <paramref name="target"/> (Rulebook §2.4): never against an
    /// object or for a no-roll spell; always against an enemy; against an ally (not the caster) caught in an area, or
    /// aimed at by a damaging spell — harmful effects roll against allies too. A spell aimed at oneself or an ally
    /// otherwise succeeds. Drop's target is hit without a roll (only its shockwave rolls; Rulebook §11).
    /// </summary>
    internal static bool Rolls(Unit caster, Unit target, AbilityDefinition ability, bool inArea)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(ability);
        return !target.IsObject && ability.Attack != AttackAttribute.None
            && (inArea || ability.Spell?.Effects.Any(e => e is DropEffect) != true)
            && (target.Faction != caster.Faction
                || (target.Id != caster.Id
                    && (inArea || ability.Spell?.Effects.Any(e => e is DamageEffect or DropEffect) == true)));
    }

    /// <summary>
    /// The roll (<see cref="Rolls"/>, with its reactions) and the effects with its outcome; <c>Hit</c> stays false on a
    /// miss. Without a roll the effects apply in full. After a melee blow the target may Cryo Snap (Rulebook §6.1, window 3).
    /// </summary>
    private static IEnumerable<PendingReaction> Resolve(CastContext cast)
    {
        foreach (var pending in RollFor(cast))
        {
            yield return pending;
        }

        foreach (var pending in Land(cast))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// An area (Rulebook §4.7): every unit's attack is rolled first, in order; then, unit by unit (still present), the
    /// effects land — the damage dice rolled once for all (<see cref="SharedRolls"/>). <paramref name="before"/> runs
    /// just before a unit's effects (its slide direction from where things stand then); <paramref name="after"/> just
    /// after (grounding); <paramref name="stop"/> ends the landing early (a charge whose caster fell).
    /// </summary>
    private static IEnumerable<PendingReaction> ResolveArea(
        IReadOnlyList<CastContext> casts,
        Action<CastContext>? before = null,
        Action<CastContext>? after = null,
        Func<bool>? stop = null)
    {
        foreach (var each in casts)
        {
            if (each.State.Phase == BattlePhase.Ended)
            {
                yield break;
            }

            if (!each.Target.IsPresent)
            {
                continue;
            }

            foreach (var pending in RollFor(each))
            {
                yield return pending;
            }
        }

        foreach (var each in casts)
        {
            if (each.State.Phase == BattlePhase.Ended || stop?.Invoke() == true)
            {
                yield break;
            }

            if (!each.Target.IsPresent)
            {
                continue;
            }

            before?.Invoke(each);
            foreach (var pending in Land(each))
            {
                yield return pending;
            }

            after?.Invoke(each);
        }
    }

    /// <summary>
    /// The attack against <see cref="CastContext.Target"/> (or none: an auto-success, the caster's own Superconductor),
    /// kept on the cast for <see cref="Land"/>.
    /// </summary>
    private static IEnumerable<PendingReaction> RollFor(CastContext cast)
    {
        var (caster, target) = (cast.Caster, cast.Target);
        if (cast.Spell.Conductor is not null && Lightning.Shields(caster, target))
        {
            cast.Hit = true; // the caster's own Superconductor: its lightning passes through, harmless (Rulebook §7)
            cast.Landed = false;
            yield break;
        }

        var attack = cast.Attack;
        var rolled = Rolls(caster, target, cast.Ability, cast.IsArea);
        if (rolled)
        {
            var armor = target.CurrentDefense();
            foreach (var pending in cast.Reactions.RollAttack(
                caster, target, cast.Ability, armor, attack, cast.Events, aimed: !cast.IsArea && !cast.IsJump,
                shared: cast.Spell.Conductor is null ? cast.Shared : null)) // one d20 per area (§4.7), Orbit Lock (§11)
            {
                yield return pending;
            }

            if (!attack.Roll.Landed)
            {
                cast.Landed = false;
                yield break;
            }
        }
        else
        {
            Reactions.LoadShot(caster, cast.Ability, attack, cast.Events); // a Fling at an object still uses Frost Tip
        }

        cast.Landed = true;
        cast.Outcome = rolled ? attack.Roll.Outcome : RollOutcome.Hit;
    }

    /// <summary>
    /// The effects of a cast whose attack (<see cref="RollFor"/>) landed, on its target. On a Miss only the caster's
    /// Heat gain still happens, in full (Rulebook §9.5).
    /// </summary>
    private static IEnumerable<PendingReaction> Land(CastContext cast)
    {
        if (!cast.Landed)
        {
            if (cast.State.Phase != BattlePhase.Ended && !cast.Target.IsObject)
            {
                foreach (var gain in cast.Spell.Effects.OfType<GainHeatEffect>())
                {
                    GainHeat(cast, gain);
                }
            }

            yield break;
        }

        var (caster, target, attack) = (cast.Caster, cast.Target, cast.Attack);
        cast.Hit = true;
        if (cast.Ammunition?.BonusDamage is { } shot)
        {
            cast.ExtraDice.Add(shot);
        }

        cast.ExtraDice.AddRange(attack.ExtraDice);
        if (!cast.Graze && cast.Spell.Effects.Any(e => e is ApplyConditionEffect or HeatingEffect or ChillingEffect))
        {
            foreach (var pending in cast.Reactions.OfferEquivalence(caster, target, cast.Events))
            {
                yield return pending; // Equivalence (Rulebook §17): before the condition lands
            }
        }

        foreach (var effect in cast.Spell.Effects)
        {
            if (cast.State.Phase == BattlePhase.Ended)
            {
                break;
            }

            foreach (var pending in Apply(cast, effect))
            {
                yield return pending;
            }
        }

        cast.Reactions.ApplyOnHit(attack, target, cast.Events, cast.Outcome); // Frost Tip on a Fling
        if (cast.MeleeDamage is { } dealt && cast.State.Phase != BattlePhase.Ended)
        {
            foreach (var pending in cast.Reactions.OfferCryoSnap(caster, target, dealt, cast.Events))
            {
                yield return pending;
            }
        }
    }

    private static IEnumerable<PendingReaction> Apply(CastContext cast, SpellEffect effect)
    {
        var (state, caster, target, ability) = (cast.State, cast.Caster, cast.Target, cast.Ability);
        switch (effect)
        {
            case DamageEffect damage:
                var dealt = RollEvents.Damage(
                    caster, target, RollPurpose.Damage, cast.Damage ?? damage.DiceFor(target), cast.Outcome,
                    cast.ExtraDice, damage.AddsMight ? 0 : -caster.DamageBonus, ability.DamageType, cast.Dice,
                    state.Rules, cast.Events, shared: cast.Shared);
                if (target.IsObject)
                {
                    dealt *= damage.ObjectMultiplier; // Acid Flask: objects take double, before Resistance (Rulebook §16)
                }

                dealt = cast.Reactions.Reflect(caster, target, dealt, ability.DamageType, cast.Events); // Equivalence

                var melee = ability.Delivery == Delivery.Melee && !cast.IsArea; // an area isn't a melee blow
                foreach (var pending in cast.Reactions.TakeDamage(
                    caster, target, dealt, ability.DamageType, melee, cast.Events))
                {
                    yield return pending;
                }

                if (melee)
                {
                    cast.MeleeDamage = dealt;
                }

                break;
            case RemoveConditionEffect remove when (!cast.Graze || remove.OnGraze) && target.HasCondition(remove.ConditionId):
                var ended = target.Conditions.First(c => c.Definition.Id == remove.ConditionId).Definition;
                target.RemoveCondition(remove.ConditionId);
                cast.Events.Add(new ConditionRemoved(target.Id, ended.Id, ended.Name));
                break;
            case RemoveConditionEffect:
                break;
            case HealingEffect heal:
                var healed = RollEvents.Roll(caster.Id, RollPurpose.Healing, heal.Amount, cast.Dice, cast.Events)
                    + caster.Attributes.Might; // healing adds Might (Rulebook §2.3), not an Elite's damage bonus
                var hpAfter = Math.Min(target.MaxHp, target.Hp + Math.Max(0, healed));
                cast.Events.Add(new UnitHealed(target.Id, hpAfter - target.Hp, hpAfter));
                target.Hp = hpAfter;
                StateOps.GetUpIfHealed(target, cast.Events); // a Downed hero gets up (Rulebook §3.3)
                break;
            case MomentumStrikeEffect momentum:
                foreach (var pending in WeaponBlow(cast, momentum.BonusDice(cast.KineticSpent)))
                {
                    yield return pending;
                }

                break;
            case HeatingEffect when !cast.Graze && cast.Reactions.IsEquivalent(target, caster):
                Temperature.Heat(state, caster, caster, cast.Dice, cast.Events, heatsCell: false); // Equivalence (§17)
                break;
            case HeatingEffect when !cast.Graze && !target.IsObject: // a Graze applies no condition (Rulebook §9.6)
                foreach (var pending in cast.Reactions.OfferQuench(caster, target, cast.Events))
                {
                    yield return pending; // Quench (Rulebook §13) may cancel the heat
                }

                if (cast.Reactions.QuenchedLast is null)
                {
                    Temperature.Heat(state, target, caster, cast.Dice, cast.Events, heatsCell: !cast.IsArea);
                }
                else if (!cast.IsArea)
                {
                    // quenched: no heat and no steam from its cell, but the oil there still ignites (Rulebook §13)
                    TerrainEffects.Ignite(state, [target.Position], cast.Events);
                }

                break;
            case HeatingEffect:
                break;
            case ChillingEffect when !cast.Graze:
                Temperature.Chill(
                    state, cast.Reactions.IsEquivalent(target, caster) ? caster : target, caster, cast.Dice, cast.Events);
                break;
            case ChillingEffect:
                break;
            case GainHeatEffect gain when !target.IsObject:
                GainHeat(cast, gain);
                break;
            case GainHeatEffect or SiphonHeatEffect or BurnCellsEffect:
                break; // an object gives no Heat; Siphon Heat and the fires act on the board
            case PushEffect when cast.IsArea && target.IsObject:
                break; // Shockwave shoves units only; a wall in it doesn't bounce the caster (Rulebook §10)
            case PushEffect push:
                foreach (var pending in PushResolver.Apply(
                    state, cast.Reactions, caster, target, ability, push, cast.Outcome, cast.Dice, cast.Events))
                {
                    yield return pending;
                }

                break;
            case ArcStepEffect when cast.Destination is { } stepTo && caster.IsAlive && state.UnitAt(stepTo) is null:
                var stepFrom = caster.Position; // a teleport: no Opportunity Attacks (Rulebook §14)
                caster.Position = stepTo;
                cast.Events.Add(new UnitTeleported(caster.Id, stepFrom, stepTo));
                TerrainEffects.AfterSlide(state, caster, [stepFrom, stepTo], cast.Dice, cast.Events);
                break;
            case ArcStepEffect:
            case ElectrifyEffect:
            case BallLightningEffect:
                break;
            case WeaponStrikeEffect:
                foreach (var pending in WeaponBlow(cast, null))
                {
                    yield return pending;
                }

                break;
            case DashEffect dash:
                foreach (var pending in WeaponBlow(cast, cast.Dashed >= dash.BonusFrom ? dash.Bonus : null))
                {
                    yield return pending;
                }

                break;
            case RestoreTokensEffect restore:
                // Haste (Rulebook §10): spent tokens come back, for Strides and weapon attacks only
                var regained = Math.Min(restore.Tokens, Math.Max(0, caster.Resources.TurnTokens - caster.Resources.Tokens));
                caster.Resources = caster.Resources with
                {
                    Tokens = caster.Resources.Tokens + regained,
                    Restored = caster.Resources.Restored + regained,
                };
                cast.Events.Add(new TokensRestored(caster.Id, regained, caster.Resources.Tokens));
                break;
            case SurgeEffect surge:
                caster.Resources = caster.Resources with { StrideBonus = caster.Resources.StrideBonus + surge.MovePoints };
                cast.Events.Add(new MovePointsGained(caster.Id, surge.MovePoints, caster.Resources.StrideBonus));
                break;
            case ApplyConditionEffect when cast.Graze:
                break; // a graze never applies a condition (Rulebook §2.2)
            case ApplyConditionEffect condition:
                var applied = state.Rules.Conditions.Get(condition.ConditionId);
                if (target.IsObject)
                {
                    break; // objects hold no conditions (Acid Flask's Corroded, Rulebook §2.4)
                }

                if (cast.Reactions.IsEquivalent(target, caster))
                {
                    StateOps.ApplyCondition(state, caster, applied, caster, cast.Events); // Equivalence (Rulebook §17)
                    break;
                }

                StateOps.ApplyCondition(state, target, applied, caster, cast.Events, aimed: !cast.IsArea);
                if (applied.Effects.Any(e => e is Conditions.ChargeAura))
                {
                    ChargeField.Pulse(state, target, cast.Events); // Magnetic Aura charges its reach at once
                }

                break;
            case LoseReactionEffect when !cast.Graze && target.IsAlive && !target.IsObject:
                if (target.HasReaction)
                {
                    target.HasReaction = false; // until its next turn (Rulebook §16)
                    cast.Events.Add(new ReactionLost(target.Id));
                }

                break;
            case PullEffect pull:
                foreach (var pending in PushResolver.Pull(
                    state, cast.Reactions, caster, target, ability, pull, cast.Outcome, cast.Dice, cast.Events))
                {
                    yield return pending;
                }

                break;
            case GravityWellEffect well when cast.Center is { } center:
                foreach (var pending in Draw(cast, well, center))
                {
                    yield return pending;
                }

                break;
            case DelayTurnEffect when !cast.Graze && !target.IsObject && target.IsAlive:
                Gravity.Delay(state, target, cast.Events); // Dilation: it acts last (Rulebook §11)
                break;
            case DelayTurnEffect:
            case OrbitLockEffect:
            case ZoneEffect:
                break;
            case DropEffect drop when cast.IsArea:
                var shock = RollEvents.Damage(
                    caster, target, RollPurpose.Damage, drop.Shockwave, cast.Outcome, cast.ExtraDice, -caster.DamageBonus,
                    ability.DamageType, cast.Dice, state.Rules, cast.Events, shared: cast.Shared); // no Might (Rulebook §11)
                foreach (var pending in cast.Reactions.TakeDamage(
                    caster, target, shock, ability.DamageType, absorbable: false, cast.Events))
                {
                    yield return pending;
                }

                break;
            case QuicklimeEffect quicklime:
                foreach (var pending in Quicklime(cast, quicklime))
                {
                    yield return pending;
                }

                break;
            case GainComponentEffect gain:
                Chemistry.Gain(caster, gain.Component, gain.Amount, cast.Events); // Refine, Crystallize (Rulebook §16)
                break;
            case ChainReactionEffect when cast.Graze || target.IsObject || !target.IsAlive:
                break;
            case ChainReactionEffect:
                foreach (var id in cast.Spread)
                {
                    StateOps.ApplyCondition(state, target, state.Rules.Conditions.Get(id), caster, cast.Events);
                }

                break;
            case FissionEffect:
            case TransmuteEffect:
            case TransposeEffect:
            case FixationEffect:
            case ExchangeEffect:
            case SolidifyEffect:
            case PermuteEffect:
            case OilEffect:
            case ToxicCloudEffect:
            case DistillEffect:
            case ReactiveSalveEffect:
            case GravityWellEffect:
            case FlareEffect:
            case DarknessEffect:
            case DropEffect:
            case LoseReactionEffect:
            case ChosenBoilEffect:
            case CondenseEffect:
            case VaporizeEffect:
            case RimeEffect:
            case WindEffect:
            case BounceEffect:
            case ChargeEffect:
                break;
            case SlideEffect slide:
                foreach (var pending in PushResolver.SlideAndCollide(
                    state, cast.Reactions, caster, target, ability, cast.Direction, slide, cast.Outcome, cast.Dice,
                    cast.Events))
                {
                    yield return pending;
                }

                break;
            default:
                throw new ArgumentException($"Unknown spell effect {effect.GetType().Name}.", nameof(effect));
        }
    }

    /// <summary>
    /// Whether <paramref name="spell"/> only makes a zone on the board (Warp Field, Slipstream, Hush): a zone and nothing
    /// else but a Heat gain. A zone with effects on units (Gravity Well, Cyclone, Heat Wave, Tempest) resolves them first.
    /// </summary>
    internal static bool ZoneOnly(SpellDefinition spell) =>
        spell.Effects.Any(e => e is ZoneEffect) && spell.Effects.All(e => e is ZoneEffect or GainHeatEffect);

    /// <summary>A gravity zone (<see cref="Gravity.CreateZone"/>) or a weather zone (<see cref="Weather.CreateZone"/>).</summary>
    private static void CreateZone(
        BattleState state, IReadOnlyList<GridPos> cells, ZoneEffect zone, GridPos center, Faction side,
        List<IBattleEvent> events)
    {
        if (Weather.IsWeather(zone.Zone))
        {
            Weather.CreateZone(state, cells, zone, center, side, events);
        }
        else
        {
            Gravity.CreateZone(state, cells, zone, center, side, events);
        }
    }

    /// <summary>
    /// Vaporize's boiling (Rulebook §13): the wet and icy ones of <paramref name="cells"/> — oil there ignites, ice thaws —
    /// boil into steam. Returns them.
    /// </summary>
    private static HashSet<GridPos> Boil(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        var boiled = cells.Where(c => state.IsWet(c) || state.Ground.Has(c, GroundState.Ice)).ToList();
        TerrainEffects.HeatWithoutBoiling(state, boiled, events);
        Water.Evaporate(state, boiled.Where(state.IsWet).ToList(), events);
        return boiled.ToHashSet();
    }

    /// <summary>
    /// Siphon Heat (Rulebook §12), no roll: the unit on <paramref name="cell"/> loses Overheated (for
    /// <see cref="SiphonHeatEffect.OverheatedHeat"/>) or else Scorched; with neither, the cell's fire goes out. Either way
    /// the caster gains the Heat. The validator has already checked that the cell holds one of them.
    /// </summary>
    private static void Siphon(
        BattleState state, Unit caster, GridPos cell, SiphonHeatEffect siphon, List<IBattleEvent> events)
    {
        var conditions = state.Rules.Conditions;
        var unit = state.UnitAt(cell);
        int heat;
        if (unit is { IsObject: false } && unit.HasCondition(conditions.Overheated.Id))
        {
            unit.RemoveCondition(conditions.Overheated.Id);
            events.Add(new ConditionRemoved(unit.Id, conditions.Overheated.Id, conditions.Overheated.Name));
            heat = siphon.OverheatedHeat;
        }
        else if (unit is { IsObject: false } && unit.HasCondition(conditions.Scorched.Id))
        {
            unit.RemoveCondition(conditions.Scorched.Id);
            events.Add(new ConditionRemoved(unit.Id, conditions.Scorched.Id, conditions.Scorched.Name));
            heat = siphon.Heat;
        }
        else if (state.Ground.Has(cell, GroundState.Burning))
        {
            TerrainEffects.Extinguish(state, cell, events);
            heat = siphon.Heat;
        }
        else
        {
            return;
        }

        StateOps.GainHeat(caster, heat, events);
    }

    /// <summary>
    /// Quicklime against a Wet unit in its area (Rulebook §16): the extra Fire (no Might; halved on a Graze), then — on a
    /// Hit only, as a Graze applies no condition (§9.6) — a heating effect, offered to Quench first; unquenched, the unit's
    /// cell dries without steam, its oil ignites and its ice thaws, and the unit is heated (Wet ends); quenched, only the
    /// oil still ignites.
    /// </summary>
    /// <summary>
    /// Fixation (Rulebook §17): the chosen cells' chemical states go (none chosen: every one in the area), units row by row
    /// first — an enemy's only on a Hit, when it takes the effect's damage + Might Chemical — then the oil, then each
    /// Toxic Cloud as a whole; 1 Precipitate per 2 removed, at most the effect's cap.
    /// </summary>
    private static IEnumerable<PendingReaction> Fixation(
        BattleState state,
        Reactions reactions,
        Unit caster,
        AbilityDefinition ability,
        FixationEffect fixation,
        GridPos cell,
        IReadOnlyList<GridPos> chosen,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        var cells = chosen.Count > 0 ? chosen : Transmutation.FixationCells(state, ability, caster, cell, fixation);
        var shared = new SharedRolls(); // the area's damage is rolled once (Rulebook §4.7)
        var removed = 0;
        var hurt = new List<Unit>();

        // every enemy's attack first (Rulebook §4.7), then the states end and the one damage roll lands
        var outcomes = new List<(Unit Unit, RollOutcome Outcome)>();
        foreach (var unit in cells.Select(state.UnitAt).OfType<Unit>().Where(u => !u.IsObject).Distinct()
                     .OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X).ToList())
        {
            if (state.Phase == BattlePhase.Ended)
            {
                yield break;
            }

            if (!unit.IsPresent || !unit.Conditions.Any(c => fixation.Conditions.Contains(c.Definition.Id)))
            {
                continue;
            }

            var outcome = RollOutcome.Hit;
            if (unit.Faction != caster.Faction)
            {
                var attack = new AttackResult();
                foreach (var pending in reactions.RollAttack(
                    caster, unit, ability, unit.CurrentDefense(), attack, events, aimed: false, shared))
                {
                    yield return pending;
                }

                outcome = attack.Roll.Outcome;
            }

            if (outcome is RollOutcome.Hit or RollOutcome.Critical) // a Graze or a Miss: it keeps the state
            {
                outcomes.Add((unit, outcome));
            }
        }

        foreach (var (unit, outcome) in outcomes)
        {
            if (state.Phase == BattlePhase.Ended)
            {
                yield break;
            }

            var held = unit.Conditions.Where(c => fixation.Conditions.Contains(c.Definition.Id)).ToList();
            if (held.Count == 0 || !unit.IsPresent)
            {
                continue;
            }

            foreach (var gone in held)
            {
                unit.RemoveCondition(gone.Definition.Id);
                events.Add(new ConditionRemoved(unit.Id, gone.Definition.Id, gone.Definition.Name));
            }

            removed += held.Count;
            if (unit.Faction != caster.Faction)
            {
                var dealt = RollEvents.Damage(caster, unit, RollPurpose.Damage, fixation.Damage, outcome, [], 0,
                    DamageType.Chemical, dice, state.Rules, events, shared: shared);
                foreach (var pending in reactions.TakeDamage(caster, unit, dealt, DamageType.Chemical, false, events))
                {
                    yield return pending;
                }

                hurt.Add(unit);
            }
        }

        StateOps.ResolveDefeats(state, hurt, events);
        if (state.Phase == BattlePhase.Ended)
        {
            yield break;
        }

        removed += Transmutation.RemoveOil(state, cells, events);
        foreach (var cloud in cells.Where(c => state.AreaEffects.Has(c, Terrain.AreaEffect.ToxicCloud)).ToList())
        {
            if (state.AreaEffects.Has(cloud, Terrain.AreaEffect.ToxicCloud))
            {
                Chemistry.Disperse(state, cloud, events); // the whole connected cloud, counted once
                removed++;
            }
        }

        Chemistry.Gain(caster, PoolKind.Precipitate, Math.Min(fixation.MaxPrecipitate, removed / 2), events);
    }

    /// <summary>
    /// Exchange (Rulebook §17): the option's condition leaves the units of the area holding it (row by row; an enemy only
    /// on a Hit), then the chosen units gain it in pick order, one per loss, each with that loser's remaining turns on
    /// its own clock (an enemy only on a Hit; one that resists doesn't use up the loss).
    /// </summary>
    private static IEnumerable<PendingReaction> Exchange(
        BattleState state,
        Reactions reactions,
        Unit caster,
        AbilityDefinition ability,
        GridPos cell,
        string? option,
        IReadOnlyList<GridPos> chosen,
        List<IBattleEvent> events)
    {
        var picked = SpellOptions.Pick(SpellOptions.For(state, caster, ability, cell), option)
            ?? throw new InvalidOperationException($"Validated Exchange at {cell} has no condition.");
        var condition = state.Rules.Conditions.Get(picked.Id);
        var area = Transmutation.AreaUnits(state, ability, caster, cell);
        var receivers = chosen.Select(state.UnitAt).OfType<Unit>()
            .Where(u => area.Contains(u) && !u.HasCondition(condition.Id)).ToList();
        var lost = new List<Conditions.ActiveCondition>();
        var shared = new SharedRolls(); // one attack d20 for the area (Rulebook §4.7)
        foreach (var holder in area.Where(u => u.HasCondition(condition.Id)).ToList())
        {
            var landed = true;
            foreach (var pending in Landed(state, reactions, caster, holder, ability, events, shared, r => landed = r))
            {
                yield return pending;
            }

            if (landed && holder.Conditions.FirstOrDefault(c => c.Definition.Id == condition.Id) is { } held)
            {
                holder.RemoveCondition(condition.Id);
                events.Add(new ConditionRemoved(holder.Id, condition.Id, condition.Name));
                lost.Add(held);
            }
        }

        var given = 0;
        foreach (var receiver in receivers)
        {
            if (given >= lost.Count || state.Phase == BattlePhase.Ended)
            {
                break;
            }

            var landed = true;
            foreach (var pending in Landed(state, reactions, caster, receiver, ability, events, shared, r => landed = r))
            {
                yield return pending;
            }

            if (!landed || !receiver.IsPresent)
            {
                continue;
            }

            var from = lost[given++];
            StateOps.ApplyCondition(state, receiver, condition, null, events); // its own clock
            if (receiver.Conditions.FirstOrDefault(c => c.Definition.Id == condition.Id) is { } gained)
            {
                receiver.SetCondition(gained with { TurnsLeft = from.TurnsLeft, SourceMight = from.SourceMight });
            }
        }
    }

    /// <summary>
    /// Whether a Transmutation spell takes hold on <paramref name="unit"/>: an ally always, an enemy only on a Hit or a
    /// Critical (rolled with its reactions); reported through <paramref name="report"/>.
    /// </summary>
    private static IEnumerable<PendingReaction> Landed(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit unit,
        AbilityDefinition ability,
        List<IBattleEvent> events,
        SharedRolls shared,
        Action<bool> report)
    {
        if (unit.Faction == caster.Faction || state.Phase == BattlePhase.Ended)
        {
            report(state.Phase != BattlePhase.Ended);
            yield break;
        }

        var attack = new AttackResult();
        foreach (var pending in reactions.RollAttack(
            caster, unit, ability, unit.CurrentDefense(), attack, events, aimed: false, shared))
        {
            yield return pending;
        }

        report(attack.Roll.Outcome is RollOutcome.Hit or RollOutcome.Critical);
    }

    private static IEnumerable<PendingReaction> Quicklime(CastContext cast, QuicklimeEffect quicklime)
    {
        var (state, caster, target) = (cast.State, cast.Caster, cast.Target);
        if (target.IsObject || !target.IsAlive || !target.HasCondition(quicklime.WetCondition))
        {
            yield break;
        }

        var fire = RollEvents.Damage(
            caster, target, RollPurpose.Damage, quicklime.FireDamage, cast.Outcome, [], -caster.DamageBonus,
            DamageType.Fire, cast.Dice, state.Rules, cast.Events, shared: cast.Shared);
        foreach (var pending in cast.Reactions.TakeDamage(
            caster, target, fire, DamageType.Fire, absorbable: false, cast.Events))
        {
            yield return pending;
        }

        if (!target.IsAlive || state.Phase == BattlePhase.Ended || cast.Graze)
        {
            yield break;
        }

        foreach (var pending in cast.Reactions.OfferQuench(caster, target, cast.Events))
        {
            yield return pending; // Quench (Rulebook §13) may cancel the heat
        }

        if (cast.Reactions.QuenchedLast is not null)
        {
            TerrainEffects.Ignite(state, [target.Position], cast.Events);
            yield break;
        }

        Chemistry.Dry(state, [target.Position], cast.Events);
        TerrainEffects.HeatWithoutBoiling(state, [target.Position], cast.Events); // oil ignites, ice thaws
        Chemistry.Dry(state, [target.Position], cast.Events); // thawed ice dries too: no steam (Rulebook §16)
        Temperature.Heat(state, target, caster, cast.Dice, cast.Events, heatsCell: false);
    }

    /// <summary>
    /// One unit of a Gravity Well (Rulebook §11): after Anchor, it slides toward <paramref name="center"/> —
    /// <see cref="GravityWellEffect.Cells"/>, or <see cref="GravityWellEffect.GrazeCells"/> on a Graze — stopping before
    /// anything in the way and at the center, with no collision damage; moved at least 1 cell, it takes the well's damage
    /// + Might (half on a Graze). Objects and a unit already on the center don't move.
    /// </summary>
    private static IEnumerable<PendingReaction> Draw(CastContext cast, GravityWellEffect well, GridPos center)
    {
        var (state, caster, target) = (cast.State, cast.Caster, cast.Target);
        if (target.IsObject || target.Position == center)
        {
            yield break;
        }

        var cells = cast.Graze ? well.GrazeCells : well.Cells;
        foreach (var pending in cast.Reactions.OfferAnchor(
            caster, target, target.ForcedMovement(cells), cast.Events))
        {
            yield return pending;
        }

        if (cast.Reactions.AnchoredLast || !target.IsAlive || state.Phase == BattlePhase.Ended)
        {
            yield break;
        }

        var (dx, dy) = GridDirection.Snap(target.Position, center);
        var moved = PushResolver.Slide(state, target, dx, dy, cells, cast.Dice, cast.Events, toward: center);
        if (well.Damage is not { } damage || moved.CellsMoved < 1 || !target.IsAlive || state.Phase == BattlePhase.Ended)
        {
            yield break;
        }

        var dealt = RollEvents.Damage(
            caster, target, RollPurpose.Damage, damage, cast.Outcome, cast.ExtraDice, 0, cast.Ability.DamageType,
            cast.Dice, state.Rules, cast.Events, shared: cast.Shared);
        foreach (var pending in cast.Reactions.TakeDamage(
            caster, target, dealt, cast.Ability.DamageType, absorbable: false, cast.Events))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Drop (Rulebook §11), for one falling unit: an automatic Hit — it loses <see cref="DropEffect.Condition"/>
    /// (Levitated) and falls for <see cref="DropEffect.Damage"/> + Might (<see cref="DropEffect.SlowDamage"/> while it
    /// holds <see cref="DropEffect.SlowCondition"/>); then each living enemy of the caster within
    /// <see cref="DropEffect.Radius"/> of the landing (row order; not the falling unit, no object) is rolled against like
    /// an area unit for the shockwave; defeats last.
    /// </summary>
    private static IEnumerable<PendingReaction> Drop(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit target,
        AbilityDefinition ability,
        SpellDefinition spell,
        DropEffect drop,
        IDiceRoller dice,
        List<IBattleEvent> events,
        SharedRolls shared)
    {
        var fall = target.HasCondition(drop.SlowCondition) ? drop.SlowDamage : drop.Damage;
        if (target.Conditions.FirstOrDefault(c => c.Definition.Id == drop.Condition) is { } held)
        {
            target.RemoveCondition(drop.Condition);
            events.Add(new ConditionRemoved(target.Id, held.Definition.Id, held.Definition.Name));
        }

        var dealt = RollEvents.Damage(
            caster, target, RollPurpose.Damage, fall, RollOutcome.Hit, [], 0, ability.DamageType, dice, state.Rules,
            events, shared: shared);
        StateOps.Damage(target, dealt, ability.DamageType, events);
        var landing = target.Position;
        var near = state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.Id != target.Id && u.Faction != caster.Faction
                && Octagonal.Distance(u.Position, landing) <= drop.Radius)
            .OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X)
            .ToList();
        var casts = near.Select(unit => new CastContext(state, reactions, caster, unit, ability, spell, null, 0, dice, events)
        {
            IsArea = true,
            Shared = shared,
        }).ToList();
        foreach (var pending in ResolveArea(casts))
        {
            yield return pending;
        }

        StateOps.ResolveDefeats(state, [target, .. near], events);
    }

    /// <summary>
    /// A blow with the caster's melee weapon (Rulebook §10: Momentum Strike, Knockback, Dash Strike, Sweep): its dice and
    /// type + Might + <paramref name="bonus"/> (Momentum Strike's dice for the kinetic spent,
    /// <see cref="MomentumStrikeEffect.BonusDice"/>; Dash Strike's after a long dash; doubled on a Critical). A melee hit, even as one of Sweep's; no kinetic gain.
    /// </summary>
    private static IEnumerable<PendingReaction> WeaponBlow(CastContext cast, DiceExpression? bonus)
    {
        var (state, caster, target) = (cast.State, cast.Caster, cast.Target);
        var weapon = OpportunityAttacks.MeleeWeaponAttack(caster, state.Rules)
            ?? throw new InvalidOperationException($"Validated weapon spell of '{caster.Id}' has no melee attack.");
        var extra = cast.ExtraDice.ToList();
        if (bonus is { } bonusDice)
        {
            extra.Add(bonusDice);
        }

        var rolled = RollEvents.Damage(
            caster, target, RollPurpose.Damage, weapon.Damage, cast.Outcome, extra, 0, weapon.DamageType,
            cast.Dice, state.Rules, cast.Events, shared: cast.Shared); // Sweep: one roll for every enemy (Rulebook §4.7)
        var dealt = rolled;
        foreach (var pending in cast.Reactions.TakeDamage(
            caster, target, dealt, weapon.DamageType, absorbable: true, cast.Events))
        {
            yield return pending;
        }

        cast.MeleeDamage = dealt;
    }

    /// <summary>
    /// Arc Discharge (Rulebook §14), after a Hit on the first target: up to <see cref="SpellDefinition.MaxJumps"/> jumps,
    /// each to <see cref="Lightning.NextJump"/> from the last unit hit (<c>LightningJumped</c>), rolled against on its own
    /// for <see cref="SpellDefinition.JumpDamage"/> + Might. A Hit grounds it and the chain goes on from it; a Graze deals
    /// half and stops the chain, a Miss stops it. Every unit jumped to is added to <paramref name="reached"/>.
    /// </summary>
    private static IEnumerable<PendingReaction> Chain(CastContext first, List<Unit> reached)
    {
        var last = first.Target;
        for (var jump = 0; jump < first.Spell.MaxJumps; jump++)
        {
            if (first.State.Phase == BattlePhase.Ended || !first.Caster.IsAlive
                || Lightning.NextJump(first.State, first.Spell, first.Caster, last, reached) is not { } to)
            {
                yield break;
            }

            reached.Add(to);
            first.Events.Add(new LightningJumped(last.Id, to.Id));
            var hit = new CastContext(
                first.State, first.Reactions, first.Caster, to, first.Ability, first.Spell, first.Ammunition,
                first.KineticSpent, first.Dice, first.Events)
            {
                Damage = first.Spell.JumpDamage,
                IsJump = true,
                Grounded = first.Grounded,
            };
            if (Lightning.JumpBonus(last) is { } bonus)
            {
                hit.ExtraDice.Add(bonus); // a jump leaving a Superconductor (Rulebook §7)
            }

            foreach (var pending in Resolve(hit))
            {
                yield return pending;
            }

            if (!hit.Hit || hit.Graze)
            {
                yield break;
            }

            Ground(hit);
            last = to;
        }
    }

    /// <summary>
    /// Ricochet (Rulebook §10), after a Hit on the first target: the shot bounces to <see cref="SpellMoves.BounceTarget"/>
    /// (<see cref="ShotRicocheted"/>), rolled against on its own for <see cref="BounceEffect.Damage"/> + Might, without the
    /// shot's bonus. The unit bounced to is added to <paramref name="reached"/>.
    /// </summary>
    private static IEnumerable<PendingReaction> Bounce(CastContext first, BounceEffect bounce, List<Unit> reached)
    {
        if (first.State.Phase == BattlePhase.Ended || !first.Caster.IsAlive
            || SpellMoves.BounceTarget(first.State, first.Caster, first.Target, bounce.Range) is not { } next)
        {
            yield break;
        }

        reached.Add(next);
        first.Events.Add(new ShotRicocheted(first.Target.Id, next.Id));
        var hit = new CastContext(
            first.State, first.Reactions, first.Caster, next, first.Ability, first.Spell, null, first.KineticSpent,
            first.Dice, first.Events)
        {
            Damage = bounce.Damage,
            IsJump = true,
        };
        foreach (var pending in Resolve(hit))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Juggernaut (Rulebook §10): the caster charges along <see cref="SpellMoves.ChargePath"/> to <paramref name="to"/>
    /// (<see cref="UnitPushed"/>; only the cell it ends on soaks or burns it; no kinetic, no Opportunity Attacks); then each
    /// enemy it passed, in order, is resolved like an area unit — a roll, the damage, and a slide of 1 cell
    /// <see cref="SpellMoves.Aside"/> (Anchor may stop it).
    /// </summary>
    private static IEnumerable<PendingReaction> Charge(
        BattleState state,
        Reactions reactions,
        Unit caster,
        AbilityDefinition ability,
        SpellDefinition spell,
        ChargeEffect charge,
        GridPos to,
        CostPlan plan,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        if (SpellMoves.ChargePath(state, caster, to, charge.Cells) is not { } path)
        {
            yield break; // validated; the cost's reactions can't block the way
        }

        var passed = SpellMoves.Passed(state, caster, path);
        var shared = new SharedRolls(); // the charge's damage is rolled once (Rulebook §4.7)
        var direction = GridDirection.Snap(caster.Position, to);
        caster.Position = to;
        events.Add(new UnitPushed(caster.Id, path, StoppedEarly: false, BlockedBy: null));
        TerrainEffects.AfterSlide(state, caster, [path[0], to], dice, events);
        var casts = passed.Where(u => u.IsPresent).Select(unit =>
            new CastContext(state, reactions, caster, unit, ability, spell, null, KineticSpent(plan), dice, events)
            {
                IsArea = true,
                Shared = shared,
            }).ToList();
        foreach (var pending in ResolveArea(
            casts,
            before: each => each.Direction = SpellMoves.Aside(state, each.Target, direction),
            stop: () => !caster.IsAlive))
        {
            yield return pending;
        }

        StateOps.ResolveDefeats(state, passed, events);
    }

    /// <summary>
    /// Dash Strike (Rulebook §10): the caster dashes along <see cref="SpellMoves.DashPath"/> to the cell before
    /// <paramref name="target"/> (<see cref="UnitPushed"/>; only the cell it ends on soaks or burns it; no kinetic, no
    /// Opportunity Attacks), then the target is resolved like one target: a roll and the weapon blow.
    /// </summary>
    private static IEnumerable<PendingReaction> Dash(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit target,
        AbilityDefinition ability,
        SpellDefinition spell,
        DashEffect dash,
        CostPlan plan,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        if (SpellMoves.DashPath(state, caster, target, dash.Cells) is not { } path)
        {
            yield break; // validated; the cost's reactions can't block the way
        }

        if (path.Count > 1)
        {
            caster.Position = path[^1];
            events.Add(new UnitPushed(caster.Id, path, StoppedEarly: false, BlockedBy: null));
            TerrainEffects.AfterSlide(state, caster, [path[0], path[^1]], dice, events);
        }

        if (!caster.IsAlive || !target.IsPresent || state.Phase == BattlePhase.Ended)
        {
            yield break; // the landing burned it down
        }

        var cast = new CastContext(
            state, reactions, caster, target, ability, spell, null, KineticSpent(plan), dice, events)
        {
            Dashed = path.Count - 1,
        };
        foreach (var pending in Resolve(cast))
        {
            yield return pending;
        }

        if (cast.Hit)
        {
            StateOps.ResolveDefeats(state, [target], events);
        }
    }

    /// <summary>
    /// Forked Spark (Rulebook §14): each of the two targets, in order, is resolved like a single target — its own roll and
    /// effects (aimed) — then defeats.
    /// </summary>
    private static IEnumerable<PendingReaction> Fork(
        BattleState state,
        Reactions reactions,
        Unit caster,
        IReadOnlyList<Unit> targets,
        AbilityDefinition ability,
        SpellDefinition spell,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        foreach (var unit in targets)
        {
            if (state.Phase == BattlePhase.Ended || !caster.IsAlive)
            {
                break;
            }

            if (!unit.IsPresent)
            {
                continue;
            }

            var each = new CastContext(state, reactions, caster, unit, ability, spell, null, 0, dice, events)
            {
                Direction = unit.Position == caster.Position ? (0, 0) : GridDirection.Snap(caster.Position, unit.Position),
            };
            foreach (var pending in Resolve(each))
            {
                yield return pending;
            }
        }

        StateOps.ResolveDefeats(state, targets, events);
    }

    /// <summary>
    /// Orbit Lock (Rulebook §11): one attack d20 against each target's Defense, aimed; if both are Hit or Critical (a Graze or a Miss on
    /// either: nothing), each may Anchor against the pull, then the pair is linked and drawn together
    /// (<see cref="Orbit.Lock"/>; an Anchored unit doesn't move now).
    /// </summary>
    private static IEnumerable<PendingReaction> OrbitLock(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit first,
        Unit second,
        AbilityDefinition ability,
        SpellDefinition spell,
        OrbitLockEffect orbit,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        var shared = new SharedRolls(); // one attack d20 for both, against each Defense (Rulebook §11)
        var casts = new[] { first, second }
            .Select(unit => new CastContext(state, reactions, caster, unit, ability, spell, null, 0, dice, events)
            {
                Shared = shared,
            })
            .ToList();
        foreach (var each in casts)
        {
            if (state.Phase == BattlePhase.Ended || !caster.IsAlive || !each.Target.IsPresent)
            {
                yield break;
            }

            foreach (var pending in RollFor(each))
            {
                yield return pending;
            }

            if (!each.Landed || each.Graze)
            {
                yield break; // both must be Hit (Rulebook §11)
            }
        }

        var held = new HashSet<UnitId>();
        foreach (var unit in new[] { first, second })
        {
            foreach (var pending in reactions.OfferAnchor(caster, unit, unit.ForcedMovement(orbit.CastCells), events))
            {
                yield return pending;
            }

            if (reactions.AnchoredLast)
            {
                held.Add(unit.Id);
            }
        }

        if (state.Phase != BattlePhase.Ended && first.IsPresent && second.IsPresent && first.IsAlive && second.IsAlive)
        {
            Orbit.Lock(state, caster, first, second, orbit, held, dice, events);
        }
    }

    /// <summary>
    /// Conduit Line (Rulebook §14): lightning between the two targets — every living unit on the line between them (both
    /// included, allies too, row order) is resolved like an area unit (a roll per unit; the caster, if on the line, is hit
    /// without one); every unit it hits is grounded (not on a Graze or a Miss).
    /// </summary>
    private static IEnumerable<PendingReaction> ConduitLine(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit first,
        Unit second,
        AbilityDefinition ability,
        SpellDefinition spell,
        AmmunitionDefinition? ammunition,
        IDiceRoller dice,
        List<IBattleEvent> events,
        List<Unit> grounded)
    {
        var units = Lightning.ConduitLineUnits(state, first.Position, second.Position);
        var shared = new SharedRolls(); // the line's damage is rolled once (Rulebook §4.7)
        var casts = units.Select(unit =>
            new CastContext(state, reactions, caster, unit, ability, spell, ammunition, 0, dice, events)
            {
                IsArea = true,
                Shared = shared,
                Grounded = grounded,
            }).ToList();
        foreach (var pending in ResolveArea(casts, after: Ground))
        {
            yield return pending;
        }

        StateOps.ResolveDefeats(state, units, events);
    }

    /// <summary>
    /// Grounding (Rulebook §9.7): a Hit or Critical of a grounding spell (<see cref="SpellDefinition.IsGrounding"/>) on a
    /// standing Charged unit — not the caster's own Superconductor — makes it lose Charged now; its heating effect waits
    /// in <see cref="CastContext.Grounded"/> for <see cref="HeatGrounded"/>. A Graze, a Miss or a Wet unit that isn't
    /// Charged doesn't ground.
    /// </summary>
    private static void Ground(CastContext cast)
    {
        var target = cast.Target;
        var charged = cast.State.Rules.Conditions.Charged.Id;
        if (!cast.Hit || cast.Graze || !cast.Spell.IsGrounding || !target.IsAlive || target.IsObject
            || Lightning.Shields(cast.Caster, target)
            || target.Conditions.FirstOrDefault(c => c.Definition.Id == charged) is not { } charge)
        {
            return;
        }

        target.RemoveCondition(charged);
        cast.Events.Add(new ConditionRemoved(target.Id, charge.Definition.Id, charge.Definition.Name));
        cast.Grounded?.Add(target);
    }

    /// <summary>
    /// The grounding heats of one spell, after its last jump (Rulebook §9.7: Resistance, §9.9): a heating effect on each
    /// grounded unit still standing — Scorched, or an overload — in the order grounded; defeats resolved.
    /// </summary>
    internal static void HeatGrounded(
        BattleState state, Unit caster, IReadOnlyList<Unit> grounded, IDiceRoller dice, List<IBattleEvent> events)
    {
        foreach (var unit in grounded.Distinct())
        {
            if (state.Phase == BattlePhase.Ended)
            {
                return;
            }

            if (unit.IsAlive && !unit.IsObject)
            {
                Temperature.Heat(state, unit, caster, dice, events, heatsCell: false);
            }
        }

        StateOps.ResolveDefeats(state, grounded, events);
    }

    private static int KineticSpent(CostPlan plan) =>
        -plan.Changes.Where(c => c.Pool == PoolKind.Kinetic).Sum(c => c.Delta);

    /// <summary>One cast's inputs and running result, shared by the resolution steps.</summary>
    private sealed class CastContext(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit target,
        AbilityDefinition ability,
        SpellDefinition spell,
        AmmunitionDefinition? ammunition,
        int kineticSpent,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        public BattleState State { get; } = state;

        public Reactions Reactions { get; } = reactions;

        public Unit Caster { get; } = caster;

        public Unit Target { get; } = target;

        public AbilityDefinition Ability { get; } = ability;

        public SpellDefinition Spell { get; } = spell;

        public AmmunitionDefinition? Ammunition { get; } = ammunition;

        public int KineticSpent { get; } = kineticSpent;

        public IDiceRoller Dice { get; } = dice;

        public List<IBattleEvent> Events { get; } = events;

        public bool Hit { get; set; }

        /// <summary>The attack rolled against the target (<see cref="RollFor"/>); empty without a roll.</summary>
        public AttackResult Attack { get; } = new();

        /// <summary>Whether <see cref="RollFor"/> let the effects land (a Hit, Critical or Graze, or no roll needed).</summary>
        public bool Landed { get; set; }

        /// <summary>One unit of an area spell: its damage is never a melee hit (no Braced, no Cryo Snap; Sweep's blows are).</summary>
        public bool IsArea { get; init; }

        /// <summary>The spell's direction (caster → clicked cell, snapped to the 8 directions): where slides go.</summary>
        public (int Dx, int Dy) Direction { get; set; }

        /// <summary>An Arc Discharge jump or a Ricochet bounce (not aimed).</summary>
        public bool IsJump { get; init; }

        /// <summary>Chain Reaction: the chemical conditions its enemies held before the cast (Rulebook §16).</summary>
        public IReadOnlyList<string> Spread { get; init; } = [];

        /// <summary>The area's clicked cell (Gravity Well's center); null outside an area.</summary>
        public GridPos? Center { get; init; }

        /// <summary>
        /// The destination picked for the caster (<c>UseAbilityCommand.SecondTarget</c>: Arc Step); null for other
        /// spells.
        /// </summary>
        public GridPos? Destination { get; init; }

        /// <summary>The cells the caster dashed before its blow (Dash Strike); 0 for other spells.</summary>
        public int Dashed { get; init; }

        /// <summary>The Heat an area's units have given the caster so far (Endothermic Cone's cap); null for one target.</summary>
        public HeatTally? HeatTally { get; init; }

        /// <summary>The area's one damage roll, shared by its units (Rulebook §4.7); null for one target.</summary>
        public SharedRolls? Shared { get; init; }

        /// <summary>The units this spell grounded so far, whose heating effects wait for its end (Rulebook §9.7).</summary>
        public List<Unit>? Grounded { get; init; }

        /// <summary>The damage of a melee blow that landed on the target (for Cryo Snap); null when none did.</summary>
        public int? MeleeDamage { get; set; }

        /// <summary>Damage dice replacing the damage effect's (an Arc Discharge jump's <c>1d6</c>, Rulebook §14); null = its own.</summary>
        public DiceExpression? Damage { get; init; }

        /// <summary>The outcome the effects apply with (a Critical doubles dice, a Graze reduces them, Rulebook §2.2).</summary>
        public RollOutcome Outcome { get; set; } = RollOutcome.Hit;

        public bool Graze => Outcome == RollOutcome.Graze;

        public List<DiceExpression> ExtraDice { get; } = [];
    }

    /// <summary>
    /// The caster's Heat from one unit (Rulebook §9.5): the full amount whatever the outcome, Miss included; in an area
    /// up to the spell's cap (Endothermic Cone: at most 4 in all).
    /// </summary>
    private static void GainHeat(CastContext cast, GainHeatEffect gain)
    {
        var heat = gain.Hit;
        if (gain.Max > 0 && cast.HeatTally is { } tally)
        {
            heat = Math.Min(heat, gain.Max - tally.Heat);
            tally.Heat += heat;
        }

        StateOps.GainHeat(cast.Caster, heat, cast.Events);
    }

    /// <summary>Heat gained across one area's units (<see cref="GainHeatEffect.Max"/>).</summary>
    private sealed class HeatTally
    {
        public int Heat { get; set; }
    }
}
