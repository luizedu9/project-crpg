using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Executes a validated spell after <c>AbilityUsed</c> (PROJECT_SPEC §4.5): pays the energy cost, rolls a d20 vs Defense against
/// an enemy target (a miss skips the effects), applies the effects in order until the battle ends, then the caster's
/// thermal consequence (hit or miss; it may overload the caster), and finally resolves defeats. It is an iterator: it
/// yields when a reaction must be answered (<see cref="Reactions"/>).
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
        GridPos? destination = null)
    {
        // Rulebook §9.5: a spell's overloads resolve after all its thermal changes
        var owns = ThermalShock.Open(state);
        foreach (var pending in Resolve(
            state, reactions, caster, ability, cell, target, dice, events, ammunition, second, chosen ?? [], destination))
        {
            yield return pending;
        }

        if (owns)
        {
            StateOps.ResolveDefeats(state, ThermalShock.Flush(state, dice, events), events);
        }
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
        GridPos? destination)
    {
        var spell = ability.Spell ?? throw new InvalidOperationException($"Spell '{ability.Id}' has no spell data.");
        var transfer = spell.Effects.OfType<ThermalTransferEffect>().Sum(t => t.TargetDelta(caster.Thermal.Value));
        var plan = spell.Cost.Plan(caster, state, chosen); // Matter: the stone cells the caster picked first
        if (!plan.IsAffordable)
        {
            throw new InvalidOperationException($"Validated spell '{ability.Id}' cost is unaffordable: {plan.Reason}.");
        }

        StateOps.PayCost(state, caster, plan, events); // Flow: the water leaves first; Matter: the stone (§4.9, §16)
        if (spell.SpendsTargetCondition && spell.TargetCondition is { } spent && target is not null
            && target.Conditions.FirstOrDefault(c => c.Definition.Id == spent) is { } held)
        {
            target.RemoveCondition(spent); // Flare: the target's Charged is part of the cost (Rulebook §15)
            events.Add(new ConditionRemoved(target.Id, held.Definition.Id, held.Definition.Name));
        }

        // Light (Rulebook §15): Shroud darkens its area, Eclipse absorbs the light in its own; neither rolls
        var board = spell.Area is { } boardArea
            && spell.Effects.Any(e => e is DarknessEffect or EclipseEffect or OilEffect or SmokeEffect)
            ? boardArea.Cells(state.MapFor(ability.Delivery), caster.Position, cell)
            : null;
        if (board is not null && spell.Effects.Any(e => e is DarknessEffect))
        {
            TerrainEffects.AddEffect(state, board, Terrain.AreaEffect.Darkness, events);
        }

        if (board is not null && spell.Effects.OfType<EclipseEffect>().FirstOrDefault() is { } eclipse)
        {
            Light.Eclipse(state, caster, board, eclipse, events);
        }

        // Chemistry (Rulebook §17): Oil Slick oils its square, Smoke Pot fills its area; neither rolls
        if (board is not null && spell.Effects.Any(e => e is OilEffect))
        {
            Chemistry.Oil(state, board, events);
        }

        if (board is not null && spell.Effects.Any(e => e is SmokeEffect))
        {
            TerrainEffects.AddEffect(state, board, Terrain.AreaEffect.Smoke, events);
        }

        // Quicklime aimed at a wet cell with no enemy on it only dries the cell: no roll, no heat (Rulebook §17)
        var drying = spell.Effects.Any(e => e is QuicklimeEffect) && (target is null || target.Faction == caster.Faction);
        if (drying)
        {
            Chemistry.Dry(state, [cell], events);
        }

        var walls = spell.Effects.OfType<WallEffect>().ToList();
        foreach (var wall in walls)
        {
            WallRaiser.Raise(state, caster, cell, wall, events);
        }

        if (spell.Effects.Any(e => e is CondenseEffect))
        {
            Water.Add(state, [cell, .. chosen], GroundChangeCause.Condense, events); // Rulebook §13
        }

        if (spell.Effects.Any(e => e is BoilEffect))
        {
            Water.Evaporate(state, [cell], events); // Rulebook §13
        }

        var cellSpell = walls.Count > 0 || board is not null || drying
            || spell.Effects.Any(e => e is CondenseEffect or DrawWaterEffect or BoilEffect);
        var landing = new List<GridPos> { cell }; // where the water the cost took lands (Rulebook §4.9)
        if (spell.Effects.Any(e => e is DrawWaterEffect))
        {
            landing.AddRange(chosen); // Draw Water's second water: the dry cell the caster picked
        }

        var direction = cell == caster.Position ? (0, 0) : GridDirection.Snap(caster.Position, cell);
        if (board is null && spell.Area is { } area) // Shroud and Eclipse touch the board only
        {
            var areaMap = state.MapFor(ability.Delivery); // melee areas (Endothermic Cone, Gust, Tidal Wave) ignore steam
            if (spell.Effects.Any(e => e is ClearSteamEffect))
            {
                ClearAir(state, area.Cells(areaMap, caster.Position, cell), events);
            }

            // Rulebook §4.7: every unit on the area's cells (Downed heroes too, §3.3), each resolved like a single
            // target; units that slide go farthest first, so the ones in front don't block them (Rulebook §13)
            var areaCells = area.Cells(state.MapFor(ability.Delivery), caster.Position, cell);
            if (plan.WaterCells.Count > 0 && area is ConeArea cone
                && cone.FarEdge(caster.Position, cell, areaCells) is { Count: > 0 } edge)
            {
                landing = edge.ToList(); // Tidal Wave carries its water to the cone's far edge (Rulebook §13)
            }

            // Freeze (Rulebook §13): the area's wet cells freeze first; only the units standing on them are resolved
            var freezing = spell.Effects.Any(e => e is FreezeEffect)
                ? Water.Freeze(state, areaCells.Where(state.IsWet).ToList(), events)
                : null;
            var slides = spell.Effects.Any(e => e is SlideEffect);
            var well = spell.Effects.Any(e => e is GravityWellEffect); // drawn to the center (Rulebook §11)
            var order = state.Initiative.Select((id, index) => (id, index)).ToDictionary(p => p.id, p => p.index);
            var targets = areaCells
                .Select(state.UnitAt)
                .OfType<Unit>()
                .Distinct()
                .Where(u => freezing is null || (freezing.Contains(u.Position) && !u.IgnoresGroundStates))
                .Where(u => !spell.SparesCaster || u.Id != caster.Id) // Tremor: every other unit (Rulebook §16)
                .OrderByDescending(u => slides ? Octagonal.Distance(caster.Position, u.Position)
                    : well ? Octagonal.Distance(cell, u.Position) : 0)
                .ThenBy(u => well ? order.GetValueOrDefault(u.Id, int.MaxValue) : 0) // a well's ties: initiative
                .ToList();
            if (spell.Effects.OfType<FlareEffect>().FirstOrDefault() is { } flare)
            {
                Light.Flare(state, cell, flare, targets, events); // lit and unveiled before the rolls (Rulebook §15)
            }

            foreach (var hit in targets)
            {
                if (state.Phase == BattlePhase.Ended)
                {
                    break;
                }

                if (!hit.IsPresent)
                {
                    continue;
                }

                var each = new CastContext(
                    state, reactions, caster, hit, ability, spell, ammunition, KineticSpent(plan), dice, events)
                {
                    IsArea = true,

                    // slides go away from the caster (Rulebook §13: Gust, Tidal Wave)
                    Direction = hit.Position == caster.Position ? (0, 0) : GridDirection.Snap(caster.Position, hit.Position),
                    Center = cell,
                };
                foreach (var pending in Resolve(each))
                {
                    yield return pending;
                }
            }

            StateOps.ResolveDefeats(state, targets, events);
            if (spell.Effects.OfType<ThermalEffect>().Any(t => t.TargetDelta > 0) && state.Phase != BattlePhase.Ended)
            {
                // an area of fire, whatever the rolls, ignites the oil in it and thaws its ice; only the chosen wet cells
                // boil (Rulebook §4.9, §12.3)
                TerrainEffects.HeatWithoutBoiling(state, areaCells, events);
                if (spell.Effects.OfType<ChosenBoilEffect>().Any())
                {
                    Water.Evaporate(state, chosen.Where(state.IsWet).ToList(), events);
                }
            }
        }
        else if (spell.SecondTarget && target is not null && second is not null
            && spell.Effects.Any(e => e is ShiftMassEffect))
        {
            foreach (var pending in ShiftMass(state, reactions, caster, target, second, ability, spell, dice, events))
            {
                yield return pending;
            }
        }
        else if (spell.Effects.OfType<DropEffect>().FirstOrDefault() is { } drop && target is not null)
        {
            foreach (var pending in Drop(state, reactions, caster, target, ability, spell, drop, dice, events))
            {
                yield return pending;
            }
        }
        else if (spell.SecondTarget && target is not null && second is not null)
        {
            foreach (var pending in ConduitLine(
                state, reactions, caster, target, second, ability, spell, ammunition, dice, events))
            {
                yield return pending;
            }
        }
        else if (spell.Effects.OfType<FractureEffect>().FirstOrDefault() is { } fracture && target is not null)
        {
            foreach (var pending in Fracture(state, reactions, caster, target, ability, spell, fracture, dice, events))
            {
                yield return pending;
            }
        }
        else if (!cellSpell && target is not null)
        {
            var cast = new CastContext(
                state, reactions, caster, target, ability, spell, ammunition, KineticSpent(plan), dice, events)
            {
                TransferDelta = transfer,
                Direction = direction,
                Destination = destination,
            };
            foreach (var pending in Resolve(cast))
            {
                yield return pending;
            }

            transfer = AttackResolver.Reduce(transfer, cast.Outcome); // a graze moves half (Rulebook §2.2)
            var reached = new List<Unit> { target };
            if (cast.Hit && !cast.Graze && spell.Conductor is { } conductor && state.Phase != BattlePhase.Ended)
            {
                Ground(target, conductor, events);
                foreach (var pending in Chain(cast, conductor, reached))
                {
                    yield return pending;
                }
            }

            if (cast.Hit)
            {
                StateOps.ResolveDefeats(state, reached, events);
            }
        }

        if (plan.WaterCells.Count > 0 && state.Phase != BattlePhase.Ended)
        {
            Water.Land(state, landing, plan.WaterCells.Count, events); // hit or miss: the water flies
        }

        // conservation (Rulebook §9.5): the caster gets the inverse of what it gives — hit or miss, once per cast
        var consequence = spell.CasterThermal - transfer;
        if (consequence != 0 && state.Phase != BattlePhase.Ended && caster.IsAlive)
        {
            ThermalShock.Shift(
                state, caster, consequence, ResourceChangeCause.Consequence, dice, events);
            StateOps.ResolveDefeats(state, [caster], events);
        }

        // Bend Light and Shroud make the caster Charged, hit or miss (Rulebook §15)
        if (spell.CasterCondition is { } gained && state.Phase != BattlePhase.Ended && caster.IsAlive)
        {
            StateOps.ApplyCondition(state, caster, state.Rules.Conditions.Get(gained), caster, events);
        }

        Light.Update(state, events); // a Luminous Aura ends Veiled within its reach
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
    /// miss. Without a roll the effects apply in full.
    /// </summary>
    private static IEnumerable<PendingReaction> Resolve(CastContext cast)
    {
        var (caster, target) = (cast.Caster, cast.Target);
        var attack = new AttackResult();
        var rolled = Rolls(caster, target, cast.Ability, cast.IsArea);
        if (rolled)
        {
            var armor = target.DefenseAgainst(cast.Ability.Delivery);
            foreach (var pending in cast.Reactions.RollAttack(
                caster, target, cast.Ability, armor, attack, cast.Events, aimed: !cast.IsArea && !cast.IsJump))
            {
                yield return pending;
            }

            if (!attack.Roll.Landed)
            {
                yield break;
            }
        }
        else
        {
            Reactions.LoadShot(caster, cast.Ability, attack, cast.Events); // a Fling at an object still uses Thermal Tip
        }

        cast.Hit = true;
        cast.Outcome = rolled ? attack.Roll.Outcome : RollOutcome.Hit;
        if (cast.Ammunition?.BonusDamage is { } shot)
        {
            cast.ExtraDice.Add(shot);
        }

        cast.ExtraDice.AddRange(attack.ExtraDice);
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

        cast.Reactions.ApplyOnHit(attack, target, cast.Events, cast.Outcome); // Thermal Tip on a Fling
        ShiftObjectByElement(cast);
    }

    /// <summary>
    /// A Fire or Ice spell that lists no thermal shift still moves an object's temperature by
    /// <see cref="MagicRules.ObjectElementShift"/> (+ for Fire, − for Ice; Cryo Barrier, Rulebook §12.4).
    /// </summary>
    private static void ShiftObjectByElement(CastContext cast)
    {
        var (target, ability) = (cast.Target, cast.Ability);
        if (!target.IsObject || !target.IsAlive || cast.State.Phase == BattlePhase.Ended
            || ability.DamageType is not (DamageType.Fire or DamageType.Ice)
            || cast.Spell.Effects.Any(e => e is ThermalEffect or ThermalTransferEffect))
        {
            return;
        }

        var shift = cast.State.Rules.Magic.ObjectElementShift;
        Water.ThermalHit(
            cast.State, target, ability.DamageType == DamageType.Fire ? shift : -shift, ResourceChangeCause.Transfer,
            cast.Dice, cast.Events);
    }

    private static IEnumerable<PendingReaction> Apply(CastContext cast, SpellEffect effect)
    {
        var (state, caster, target, ability) = (cast.State, cast.Caster, cast.Target, cast.Ability);
        switch (effect)
        {
            case DamageEffect damage:
                var dealt = RollEvents.Damage(
                    caster, target, RollPurpose.Damage, cast.Damage ?? damage.DiceFor(target), cast.Outcome,
                    cast.ExtraDice, 0, ability.DamageType, cast.Dice, state.Rules, cast.Events);
                if (target.IsObject)
                {
                    dealt *= damage.ObjectMultiplier; // Acid Flask: objects take double, before Resistance (Rulebook §17)
                }

                var melee = ability.Delivery == Delivery.Melee && !cast.IsArea; // an area isn't a melee blow
                foreach (var pending in cast.Reactions.TakeDamage(
                    caster, target, dealt, ability.DamageType, melee, cast.Events, meleeHit: melee, graze: cast.Graze))
                {
                    yield return pending;
                }

                break;
            case ThermalTransferEffect when cast.TransferDelta != 0:
                ThermalShock.Shift(
                    state, target, AttackResolver.Reduce(cast.TransferDelta, cast.Outcome), ResourceChangeCause.Transfer,
                    cast.Dice, cast.Events);
                break;
            case ThermalTransferEffect:
                break;
            case RemoveConditionEffect remove when !cast.Graze && target.HasCondition(remove.ConditionId):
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
                foreach (var pending in MomentumStrike(cast, momentum))
                {
                    yield return pending;
                }

                break;
            case ThermalEffect thermal when thermal.TargetDelta > 0 && !target.IsObject:
                foreach (var pending in cast.Reactions.OfferQuench(caster, target, cast.Events))
                {
                    yield return pending; // Quench (Rulebook §13) may cancel the heat
                }

                if (cast.Reactions.QuenchedLast is null)
                {
                    Water.ThermalHit(
                        state, target, AttackResolver.Reduce(thermal.TargetDelta, cast.Outcome),
                        ResourceChangeCause.Transfer, cast.Dice, cast.Events, heatsCell: !cast.IsArea);
                }
                else if (!cast.IsArea)
                {
                    // quenched: no heat and no steam from its cell, but the oil there still ignites (Rulebook §13)
                    TerrainEffects.Ignite(state, [target.Position], cast.Events);
                }

                break;
            case ThermalEffect thermal:
                Water.ThermalHit(
                    state, target, AttackResolver.Reduce(thermal.TargetDelta, cast.Outcome),
                    ResourceChangeCause.Transfer, cast.Dice, cast.Events);
                break;
            case WallEffect:
                break;
            case PushEffect push:
                foreach (var pending in PushResolver.Apply(
                    state, cast.Reactions, caster, target, ability, push, cast.Outcome, cast.Dice, cast.Events))
                {
                    yield return pending;
                }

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

                foreach (var pending in cast.Reactions.OfferNeutralize(caster, target, applied.Id, cast.Events))
                {
                    yield return pending; // Neutralize (Rulebook §17) may prevent Corroded or Poisoned
                }

                if (cast.Reactions.NeutralizedLast is not null)
                {
                    break;
                }

                StateOps.ApplyCondition(state, target, applied, caster, cast.Events, aimed: !cast.IsArea);
                if (applied.Effects.Any(e => e is Conditions.ChargeAura))
                {
                    ChargeField.Pulse(state, target, cast.Events); // Magnetic Aura charges its reach at once
                }

                break;
            case GroundSlideEffect slide when cast.Destination is { } to:
                Carry(cast, slide, to);
                break;
            case LoseReactionEffect when !cast.Graze && target.IsAlive && !target.IsObject:
                if (target.HasReaction)
                {
                    target.HasReaction = false; // until its next turn (Rulebook §16)
                    cast.Events.Add(new ReactionLost(target.Id));
                }

                break;
            case FractureEffect fracture:
                var burst = RollEvents.Damage(
                    caster, target, RollPurpose.Damage, fracture.BurstDamage, cast.Outcome, cast.ExtraDice, 0,
                    ability.DamageType, cast.Dice, state.Rules, cast.Events);
                foreach (var pending in cast.Reactions.TakeDamage(
                    caster, target, burst, ability.DamageType, absorbable: false, cast.Events))
                {
                    yield return pending;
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
            case ShiftMassEffect when cast.Graze:
                break; // a graze never applies a condition (Rulebook §2.2)
            case ShiftMassEffect shift:
                StateOps.ApplyCondition(
                    state, target, state.Rules.Conditions.Get(cast.IsSecond ? shift.SecondCondition : shift.FirstCondition),
                    caster, cast.Events, aimed: true);
                break;
            case DropEffect drop when cast.IsArea:
                var shock = RollEvents.Damage(
                    caster, target, RollPurpose.Damage, drop.Shockwave, cast.Outcome, cast.ExtraDice, -caster.DamageBonus,
                    ability.DamageType, cast.Dice, state.Rules, cast.Events); // the shockwave adds no Might (Rulebook §11)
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
            case RefineEffect refine:
                Chemistry.Refine(caster, refine, cast.Dice, cast.Events);
                break;
            case OilEffect:
            case SmokeEffect:
            case GravityWellEffect:
            case FlareEffect:
            case DarknessEffect:
            case EclipseEffect:
            case DropEffect:
            case GroundSlideEffect:
            case LoseReactionEffect:
            case ChosenBoilEffect:
            case ClearSteamEffect:
            case CondenseEffect:
            case DrawWaterEffect:
            case BoilEffect:
            case FreezeEffect:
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
    /// Quicklime against a Wet target (Rulebook §17): the extra Fire (no Might; halved on a Graze), then the heat — offered
    /// to Quench first; unquenched, the target's cell dries without steam, its oil ignites and its ice thaws, and the heat
    /// (half on a Graze) removes Wet; quenched, only the oil still ignites.
    /// </summary>
    private static IEnumerable<PendingReaction> Quicklime(CastContext cast, QuicklimeEffect quicklime)
    {
        var (state, caster, target) = (cast.State, cast.Caster, cast.Target);
        if (target.IsObject || !target.IsAlive || !target.HasCondition(quicklime.WetCondition))
        {
            yield break;
        }

        var fire = RollEvents.Damage(
            caster, target, RollPurpose.Damage, quicklime.FireDamage, cast.Outcome, [], -caster.DamageBonus,
            DamageType.Fire, cast.Dice, state.Rules, cast.Events);
        foreach (var pending in cast.Reactions.TakeDamage(
            caster, target, fire, DamageType.Fire, absorbable: false, cast.Events))
        {
            yield return pending;
        }

        if (!target.IsAlive || state.Phase == BattlePhase.Ended)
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
        Chemistry.Dry(state, [target.Position], cast.Events); // thawed ice dries too: no steam (Rulebook §17)
        Water.ThermalHit(
            state, target, AttackResolver.Reduce(quicklime.Heat, cast.Outcome), ResourceChangeCause.Transfer, cast.Dice,
            cast.Events, heatsCell: false);
    }

    /// <summary>
    /// Ground Slide (Rulebook §16): the target is carried along <see cref="GroundSlide.Path"/> to <paramref name="to"/>
    /// (<see cref="UnitPushed"/>, never stopped early); the rubble on the cells it enters is smoothed; water and fire
    /// there act as on any slide.
    /// </summary>
    private static void Carry(CastContext cast, GroundSlideEffect slide, GridPos to)
    {
        var (state, target) = (cast.State, cast.Target);
        if (!target.IsAlive || GroundSlide.Path(state, target, to, slide.Cells) is not { } path)
        {
            return; // validated; a reaction before it may have moved or felled the target
        }

        target.Position = to;
        cast.Events.Add(new UnitPushed(target.Id, path, StoppedEarly: false, BlockedBy: null));
        Stone.Smooth(state, path.Skip(1).ToList(), cast.Events);
        TerrainEffects.AfterSlide(state, target, path, cast.Dice, cast.Events);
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
        if (moved.CellsMoved < 1 || !target.IsAlive || state.Phase == BattlePhase.Ended)
        {
            yield break;
        }

        var dealt = RollEvents.Damage(
            caster, target, RollPurpose.Damage, well.Damage, cast.Outcome, cast.ExtraDice, 0, cast.Ability.DamageType,
            cast.Dice, state.Rules, cast.Events);
        foreach (var pending in cast.Reactions.TakeDamage(
            caster, target, dealt, cast.Ability.DamageType, absorbable: false, cast.Events))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Shift Mass (Rulebook §11): the first target, then the second, each resolved on its own like a single target (a roll
    /// when it is an enemy): the first gains <see cref="ShiftMassEffect.FirstCondition"/>, the second
    /// <see cref="ShiftMassEffect.SecondCondition"/>.
    /// </summary>
    private static IEnumerable<PendingReaction> ShiftMass(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit first,
        Unit second,
        AbilityDefinition ability,
        SpellDefinition spell,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        foreach (var (unit, isSecond) in new[] { (first, false), (second, true) })
        {
            if (state.Phase == BattlePhase.Ended || !caster.IsAlive || !unit.IsAlive)
            {
                continue;
            }

            var each = new CastContext(state, reactions, caster, unit, ability, spell, null, 0, dice, events)
            {
                IsSecond = isSecond,
            };
            foreach (var pending in Resolve(each))
            {
                yield return pending;
            }
        }
    }

    /// <summary>
    /// Drop (Rulebook §11): an automatic Hit — the target loses the spell's <see cref="SpellDefinition.TargetCondition"/>
    /// (Levitated) and falls for <see cref="DropEffect.Damage"/> + Might (<see cref="DropEffect.HeavyDamage"/> while it
    /// holds <see cref="DropEffect.HeavyCondition"/>); then each living enemy of the caster within
    /// <see cref="DropEffect.Radius"/> of the landing (row order; not the target, no object) is rolled against like an
    /// area unit for the shockwave; defeats last.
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
        List<IBattleEvent> events)
    {
        var fall = target.HasCondition(drop.HeavyCondition) ? drop.HeavyDamage : drop.Damage;
        if (spell.TargetCondition is { } floating
            && target.Conditions.FirstOrDefault(c => c.Definition.Id == floating) is { } held)
        {
            target.RemoveCondition(floating);
            events.Add(new ConditionRemoved(target.Id, held.Definition.Id, held.Definition.Name));
        }

        var dealt = RollEvents.Damage(
            caster, target, RollPurpose.Damage, fall, RollOutcome.Hit, [], 0, ability.DamageType, dice, state.Rules,
            events);
        StateOps.Damage(target, dealt, ability.DamageType, events);
        var landing = target.Position;
        var near = state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.Id != target.Id && u.Faction != caster.Faction
                && Octagonal.Distance(u.Position, landing) <= drop.Radius)
            .OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X)
            .ToList();
        foreach (var unit in near)
        {
            if (state.Phase == BattlePhase.Ended)
            {
                break;
            }

            var each = new CastContext(state, reactions, caster, unit, ability, spell, null, 0, dice, events)
            {
                IsArea = true,
            };
            foreach (var pending in Resolve(each))
            {
                yield return pending;
            }
        }

        StateOps.ResolveDefeats(state, [target, .. near], events);
    }

    /// <summary>
    /// Fracture (Rulebook §16): the object takes <see cref="FractureEffect.ObjectDamage"/> + Might (no roll); then every
    /// other living unit with a cell within <see cref="FractureEffect.Radius"/> of the object's cells (row order; allies,
    /// the caster and other objects too) is resolved like an area unit for the burst damage; defeats last.
    /// </summary>
    private static IEnumerable<PendingReaction> Fracture(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit target,
        AbilityDefinition ability,
        SpellDefinition spell,
        FractureEffect fracture,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        var dealt = RollEvents.Damage(
            caster, target, RollPurpose.Damage, fracture.ObjectDamage, RollOutcome.Hit, [], 0, ability.DamageType,
            dice, state.Rules, events);
        StateOps.Damage(target, dealt, ability.DamageType, events);
        var near = state.Units
            .Where(u => u.IsAlive && u.Id != target.Id
                && u.Cells.Any(c => target.Cells.Any(o => Octagonal.Distance(c, o) <= fracture.Radius)))
            .OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X)
            .ToList();
        foreach (var unit in near)
        {
            if (state.Phase == BattlePhase.Ended)
            {
                break;
            }

            var each = new CastContext(state, reactions, caster, unit, ability, spell, null, 0, dice, events)
            {
                IsArea = true,
            };
            foreach (var pending in Resolve(each))
            {
                yield return pending;
            }
        }

        StateOps.ResolveDefeats(state, [target, .. near], events);
    }

    /// <summary>
    /// Gust (Rulebook §13): the steam and smoke on every cell of the area blow away before its units are resolved (the
    /// area is computed ignoring them: wind isn't stopped by them).
    /// </summary>
    private static void ClearAir(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        foreach (var effect in new[] { Terrain.AreaEffect.Steam, Terrain.AreaEffect.Smoke })
        {
            var cleared = cells.Where(c => state.AreaEffects.Remove(c, effect)).OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
            if (cleared.Count > 0)
            {
                events.Add(new AreaEffectChanged(effect, [], cleared));
            }
        }

        Water.UpdateBlind(state, events);
    }

    /// <summary>
    /// Momentum Strike (Rulebook §10): the hit deals the caster's melee attack damage (its dice and type) + Might +
    /// the bonus dice for the kinetic spent (<see cref="MomentumStrikeEffect.BonusDice"/>; doubled on a Critical). No
    /// kinetic gain.
    /// </summary>
    private static IEnumerable<PendingReaction> MomentumStrike(CastContext cast, MomentumStrikeEffect momentum)
    {
        var (state, caster, target) = (cast.State, cast.Caster, cast.Target);
        var weapon = OpportunityAttacks.MeleeWeaponAttack(caster, state.Rules)
            ?? throw new InvalidOperationException($"Validated Momentum Strike of '{caster.Id}' has no melee attack.");
        var extra = cast.ExtraDice.ToList();
        if (momentum.BonusDice(cast.KineticSpent) is { } bonusDice)
        {
            extra.Add(bonusDice);
        }

        var rolled = RollEvents.Damage(
            caster, target, RollPurpose.Damage, weapon.Damage, cast.Outcome, extra, 0, weapon.DamageType,
            cast.Dice, state.Rules, cast.Events);
        var dealt = rolled;
        foreach (var pending in cast.Reactions.TakeDamage(
            caster, target, dealt, weapon.DamageType, absorbable: true, cast.Events, meleeHit: true, graze: cast.Graze))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Arc Discharge (Rulebook §14), after a Hit on the first target: up to <see cref="SpellDefinition.MaxJumps"/> jumps,
    /// each to <see cref="Lightning.NextJump"/> from the last unit hit (<c>LightningJumped</c>), rolled against on its own
    /// for <see cref="SpellDefinition.JumpDamage"/> + Might. A Hit grounds it and the chain goes on from it; a Graze deals
    /// half and stops the chain, a Miss stops it. Every unit jumped to is added to <paramref name="reached"/>.
    /// </summary>
    private static IEnumerable<PendingReaction> Chain(CastContext first, string conductor, List<Unit> reached)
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
            };
            foreach (var pending in Resolve(hit))
            {
                yield return pending;
            }

            if (!hit.Hit || hit.Graze)
            {
                yield break;
            }

            Ground(to, conductor, first.Events);
            last = to;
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
        List<IBattleEvent> events)
    {
        var units = Lightning.ConduitLineUnits(state, first.Position, second.Position);
        foreach (var unit in units)
        {
            if (state.Phase == BattlePhase.Ended)
            {
                break;
            }

            var each = new CastContext(state, reactions, caster, unit, ability, spell, ammunition, 0, dice, events)
            {
                IsArea = true,
            };
            foreach (var pending in Resolve(each))
            {
                yield return pending;
            }

            if (each.Hit && !each.Graze && spell.Conductor is { } conductor && unit.IsAlive)
            {
                Ground(unit, conductor, events);
            }
        }

        StateOps.ResolveDefeats(state, units, events);
    }

    /// <summary>Lightning grounds <paramref name="unit"/>: it loses <paramref name="conductor"/> (<c>ConditionRemoved</c>).</summary>
    private static void Ground(Unit unit, string conductor, List<IBattleEvent> events)
    {
        if (unit.Conditions.FirstOrDefault(c => c.Definition.Id == conductor) is not { } charge)
        {
            return;
        }

        unit.RemoveCondition(conductor);
        events.Add(new ConditionRemoved(unit.Id, charge.Definition.Id, charge.Definition.Name));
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

        /// <summary>One unit of an area spell: its damage is never a melee hit (no Absorb Impact, no Cryo Snap).</summary>
        public bool IsArea { get; init; }

        /// <summary>The spell's direction (caster → clicked cell, snapped to the 8 directions): where slides go.</summary>
        public (int Dx, int Dy) Direction { get; init; }

        /// <summary>An Arc Discharge jump (not aimed: no Bulwark).</summary>
        public bool IsJump { get; init; }

        /// <summary>The area's clicked cell (Gravity Well's center); null outside an area.</summary>
        public GridPos? Center { get; init; }

        /// <summary>Shift Mass's second target (it gains the second condition).</summary>
        public bool IsSecond { get; init; }

        /// <summary>Ground Slide's destination (<c>UseAbilityCommand.SecondTarget</c>); null for other spells.</summary>
        public GridPos? Destination { get; init; }

        /// <summary>Thermal Transfer's shift on the target (the caster gets the inverse); 0 for other spells.</summary>
        public int TransferDelta { get; init; }

        /// <summary>Damage dice replacing the damage effect's (an Arc Discharge jump's <c>1d6</c>, Rulebook §14); null = its own.</summary>
        public DiceExpression? Damage { get; init; }

        /// <summary>The outcome the effects apply with (a Critical doubles dice, a Graze reduces them, Rulebook §2.2).</summary>
        public RollOutcome Outcome { get; set; } = RollOutcome.Hit;

        public bool Graze => Outcome == RollOutcome.Graze;

        public List<DiceExpression> ExtraDice { get; } = [];
    }
}
