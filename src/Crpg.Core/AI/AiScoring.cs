using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>A candidate command, its expected value and the action tokens it costs.</summary>
internal readonly record struct Scored(ICommand Command, double Value, int Tokens)
{
    /// <summary>Value per action token (Rulebook §5.2): how brains compare a cheap swing with an expensive spell.</summary>
    internal double PerToken => Value / Math.Max(1, Tokens);
}

/// <summary>
/// The shared expected-value scorer (PROJECT_SPEC §4.8): weapon attacks and every scorable cast are valued from their
/// effects with the real Hit and Graze chances (Rulebook §2.2) — damage counts in full on a Hit and half on a Graze,
/// conditions only on a Hit — for every unit they reach, allies included (Rulebook §2.4), and compared per token.
/// </summary>
internal static class AiScoring
{
    /// <summary>Score per point of average damage.</summary>
    internal const double DamageWeight = 0.5;

    private const double KillBonus = 4;
    private const double OverloadBonus = 10;
    private const double LeanBonus = 2;
    private const double SelfOverloadPenalty = 8;
    private const double CasterThermalWeight = 0.5;
    private const double AllyHarmWeight = 1.5;
    private const double ComboBonus = 1;
    private const double RefreshWeight = 0.25;
    private const double IgniteHarm = 2.5;
    private const double SlipHarm = 1;
    private const double LoseReactionHarm = 0.5;
    private const double UrgentHealWeight = 1.5;
    private const double ManaWeight = 0.2;
    private const double PoolWeight = 0.1;
    private const double ReagentWeight = 0.5;

    /// <summary>The least a cast must gain (before its cost) to be worth its tokens and resources at all.</summary>
    private const double MinimumGain = 0.5;

    /// <summary>
    /// Known spells the scorer can value: not reactions, not two-target spells, and none of the effects that need real
    /// planning (walls and pillars, Ground Slide, Shroud, Eclipse, Refine, Condense and Draw Water — see
    /// <see cref="FlowTactics"/> —, Shift Mass, Fracture, Smoke Pot, Surge).
    /// </summary>
    internal static IEnumerable<AbilityDefinition> ScorableSpells(Unit self) =>
        self.Abilities.Where(a => a.Spell is { } s && !a.IsReaction && !s.SecondTarget && !s.Effects.Any(Unscored));

    /// <summary>The scorable spells the unit can pay for now without HP (and has loaded shot for, for Fling).</summary>
    internal static List<AbilityDefinition> AffordableSpells(Battle.IReadOnlyBattleState state, Unit self) =>
        ScorableSpells(self)
            .Where(s => s.Spell!.Cost.Plan(self, state) is { IsAffordable: true, CastsWithHp: false }
                && (s.Ammunition is not { } ammo || self.Inventory.HasAmmunition(ammo)))
            .ToList();

    private static bool Unscored(SpellEffect effect) =>
        effect is WallEffect or GroundSlideEffect or DarknessEffect or EclipseEffect or RefineEffect or CondenseEffect
            or DrawWaterEffect or ShiftMassEffect or FractureEffect or SmokeEffect or SurgeEffect or ReactionEffect;

    /// <summary>
    /// The best valid cast of <paramref name="spells"/> now, by net value (gain − cost) per token; only casts whose gain
    /// is at least <see cref="MinimumGain"/> (a weak but useful cast still beats doing nothing). Ties → the lowest-HP
    /// unit on the target cell, the nearest, the cell (row, column), spell order.
    /// </summary>
    internal static Scored? BestCast(AiContext context, Unit self, IReadOnlyList<AbilityDefinition> spells)
    {
        ArgumentNullException.ThrowIfNull(context);
        var exploits = Exploits(context, self);
        return spells
            .SelectMany((spell, order) => context.TargetCells(spell.Id).Select(cell => (spell, order, cell)))
            .Select(c => (c.spell, c.order, c.cell, Gain: CastGain(context, self, c.spell, c.cell, exploits)))
            .Where(c => c.Gain >= MinimumGain)
            .Select(c => (c.order, c.cell,
                Scored: new Scored(
                    new UseAbilityCommand(self.Id, c.spell.Id, c.cell, Chosen: BoilUnderEnemies(context, self, c.spell, c.cell)),
                    c.Gain!.Value - CasterCost(context, self, c.spell), self.TokenCost(c.spell))))
            .OrderByDescending(c => c.Scored.PerToken)
            .ThenBy(c => context.State.UnitAt(c.cell)?.Hp ?? int.MaxValue)
            .ThenBy(c => Octagonal.Distance(self.Position, c.cell))
            .ThenBy(c => c.cell.Y)
            .ThenBy(c => c.cell.X)
            .ThenBy(c => c.order)
            .Select(c => (Scored?)c.Scored)
            .FirstOrDefault(c => context.Validate(c!.Value.Command).IsValid);
    }

    /// <summary>
    /// The best valid weapon or innate attack matching <paramref name="filter"/>, by value per token
    /// (<see cref="AttackValue"/>); ties → lowest HP, nearest, id, ability order. Downed heroes (Rulebook §3.3) only when
    /// no standing enemy can be attacked. Null when none is valid.
    /// </summary>
    internal static Scored? BestAttack(AiContext context, Unit self, Func<AbilityDefinition, bool> filter) =>
        BestAttackOn(context, self, filter, AiTactics.Enemies(context, self))
        ?? BestAttackOn(context, self, filter, AiTactics.DownedEnemies(context, self));

    private static Scored? BestAttackOn(
        AiContext context, Unit self, Func<AbilityDefinition, bool> filter, IEnumerable<Unit> targets) =>
        targets
            .SelectMany(target => self.Abilities.Where(filter).Select((ability, order) => (target, ability, order)))
            .Select(c => (c.target, c.order, Command: new UseAbilityCommand(self.Id, c.ability.Id, c.target.Position),
                Value: AttackValue(context, self, c.target, c.ability), Tokens: self.TokenCost(c.ability)))
            .Where(c => context.Validate(c.Command).IsValid)
            .Select(c => (c.target, c.order, Scored: new Scored(c.Command, c.Value, c.Tokens)))
            .OrderByDescending(c => c.Scored.PerToken)
            .ThenBy(c => c.target.Hp)
            .ThenBy(c => Octagonal.Distance(self.Position, c.target.Position))
            .ThenBy(c => c.target.Id.Value, StringComparer.Ordinal)
            .ThenBy(c => c.order)
            .Select(c => (Scored?)c.Scored)
            .FirstOrDefault();

    /// <summary>
    /// A weapon or innate attack on <paramref name="target"/>: its dice + the user's damage bonus + the loaded
    /// ammunition's bonus dice, expected with the Hit and Graze chances, a bonus when it would defeat the target, plus
    /// the ammunition's on-hit heat as a thermal shift.
    /// </summary>
    internal static double AttackValue(AiContext context, Unit self, Unit target, AbilityDefinition attack)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(attack);
        var (hit, graze) = context.Odds(attack, target, inArea: false);
        var ammo = self.Inventory.AmmunitionFor(attack.Ammunition);
        var damage = Average(attack.Damage) + self.DamageBonus + (ammo?.BonusDamage is { } bonus ? Average(bonus) : 0);
        var heat = ammo?.OnHit.OfType<ThermalEffect>().Sum(t => ThermalScore(target, t.TargetDelta)) ?? 0;
        return DamageValue(damage, target, hit, graze) + (heat * (hit + (graze / 2)));
    }

    /// <summary>
    /// What casting <paramref name="spell"/> at <paramref name="cell"/> gains, before its cost to the caster
    /// (<see cref="CasterCost"/>): the harm to every enemy it reaches minus 1.5 × the harm to every ally (a benefit to an
    /// ally counts once), plus its terrain (oil it ignites or lays, steam it makes), its lightning jumps and Drop's
    /// shockwave. Null when an area would catch its own caster (unless it spares it).
    /// </summary>
    internal static double? CastGain(
        AiContext context, Unit self, AbilityDefinition spell, GridPos cell, IReadOnlySet<string> exploits)
    {
        var data = spell.Spell ?? throw new ArgumentException($"'{spell.Id}' is not a spell.", nameof(spell));
        var state = context.State;
        IReadOnlyList<GridPos> cells = data.Area is null ? [cell] : context.AreaCells(spell.Id, cell);
        var units = (data.Area is null ? [state.UnitAt(cell)] : cells.Select(state.UnitAt))
            .OfType<Unit>().Where(u => u.IsAlive && !u.IsObject).Distinct().ToList();
        if (data.Area is not null && units.Any(u => u.Id == self.Id))
        {
            if (!data.SparesCaster)
            {
                return null; // never caught in its own area
            }

            units.RemoveAll(u => u.Id == self.Id);
        }

        var value = units.Sum(u => Side(self, u, UnitHarm(context, self, spell, u, data.Area is not null, cell, exploits)));
        value += TerrainValue(context, self, data, cells, exploits);
        if (data.Area is null && units.FirstOrDefault() is { } target && target.Faction != self.Faction)
        {
            value += JumpValue(context, self, spell, target) + ShockwaveValue(context, self, spell, target);
        }

        return value;
    }

    /// <summary>Harm to an enemy counts as is; harm to an ally (or the caster) counts 1.5 times against; a benefit to it once.</summary>
    private static double Side(Unit self, Unit unit, double harm) =>
        unit.Faction != self.Faction ? harm : harm > 0 ? -AllyHarmWeight * harm : -harm;

    /// <summary>
    /// The expected harm of <paramref name="spell"/> to one <paramref name="unit"/> (negative = a benefit): damage (Crush's
    /// boosted dice, Momentum Strike's previewed dice, Gravity Well, Drop, Quicklime's extra Fire on a Wet unit,
    /// collisions of shoves, pulls and slides), thermal shifts, conditions (with a combo bonus when the caster's side can
    /// exploit them), removed conditions, healing and a lost reaction.
    /// </summary>
    private static double UnitHarm(
        AiContext context, Unit self, AbilityDefinition spell, Unit unit, bool inArea, GridPos cell, IReadOnlySet<string> exploits)
    {
        var data = spell.Spell!;
        var state = context.State;
        if (data.Effects.Any(e => e is FreezeEffect) && (!state.IsWet(unit.Position) || unit.IgnoresGroundStates))
        {
            return 0; // Freeze resolves only the units on the water it freezes (Rulebook §13)
        }

        var (hit, graze) = context.Odds(spell, unit, inArea);
        var landed = hit + (graze / 2);
        var hostile = unit.Faction != self.Faction;
        var ammo = self.Inventory.AmmunitionFor(spell.Ammunition);
        var damage = 0.0;
        var harm = 0.0;
        foreach (var effect in data.Effects)
        {
            switch (effect)
            {
                case DamageEffect d:
                    damage += Average(d.DiceFor(unit)) + self.DamageBonus + (ammo?.BonusDamage is { } b ? Average(b) : 0);
                    break;
                case MomentumStrikeEffect:
                    damage += context.PreviewAverageDamage(spell, unit.Position);
                    break;
                case GravityWellEffect w when unit.Position != cell && !Unmovable(unit):
                    damage += Average(w.Damage) + self.DamageBonus;
                    break;
                case DropEffect drop:
                    damage += Average(unit.HasCondition(drop.HeavyCondition) ? drop.HeavyDamage : drop.Damage) + self.DamageBonus;
                    break;
                case QuicklimeEffect q when unit.HasCondition(q.WetCondition):
                    damage += Average(q.FireDamage);
                    harm += ThermalScore(unit, q.Heat) * landed;
                    break;
                case PushEffect p:
                    harm += ForcedHarm(context, self, unit, p.Cells, p.CollisionDamage, toward: false, exploits) * landed;
                    break;
                case PullEffect p:
                    harm += ForcedHarm(context, self, unit, p.Cells, p.CollisionDamage, toward: true, exploits) * landed;
                    break;
                case SlideEffect s:
                    harm += ForcedHarm(context, self, unit, s.Cells, s.CollisionDamage, toward: false, exploits, s.AddsMight)
                        * landed;
                    break;
                case ThermalEffect t:
                    harm += ThermalScore(unit, t.TargetDelta) * landed;
                    break;
                case ThermalTransferEffect t when t.TargetDelta(self.Thermal.Value) is var shift and not 0:
                    harm += ThermalScore(unit, shift) * landed;
                    break;
                case ApplyConditionEffect c:
                    harm += ConditionHarm(context, unit, c.ConditionId, hostile, exploits) * hit;
                    break;
                case RemoveConditionEffect r when unit.HasCondition(r.ConditionId):
                    harm -= ConditionValue.Harm(context, state.Rules.Conditions.Get(r.ConditionId), unit) * hit;
                    break;
                case HealingEffect h when unit.MaxHp - unit.Hp is var missing and > 0:
                    harm -= Math.Min(Average(h.Amount) + self.Attributes.Might, missing) * DamageWeight
                        * (unit.Hp * 2 <= unit.MaxHp ? UrgentHealWeight : 1);
                    break;
                case LoseReactionEffect:
                    harm += LoseReactionHarm * hit;
                    break;
            }
        }

        harm += (ammo?.OnHit.OfType<ThermalEffect>().Sum(t => ThermalScore(unit, t.TargetDelta)) ?? 0) * landed;
        return harm + (damage > 0 ? DamageValue(damage, unit, hit, graze) : 0);
    }

    /// <summary>Average <paramref name="damage"/> expected over the outcomes, plus the defeat bonus (Graze: half damage).</summary>
    private static double DamageValue(double damage, Unit target, double hit, double graze) =>
        (damage * DamageWeight * (hit + (graze / 2)))
        + (damage >= target.Hp ? KillBonus * hit : 0)
        + (Math.Ceiling(damage / 2) >= target.Hp ? KillBonus * graze : 0);

    private static double ConditionHarm(
        AiContext context, Unit unit, string conditionId, bool hostile, IReadOnlySet<string> exploits)
    {
        var harm = ConditionValue.Harm(context, context.State.Rules.Conditions.Get(conditionId), unit)
            + (hostile && exploits.Contains(conditionId) ? ComboBonus : 0);
        return !unit.HasCondition(conditionId) ? harm : harm > 0 ? harm * RefreshWeight : 0;
    }

    /// <summary>
    /// A shove (away from the caster), pull (toward it) or slide of <paramref name="cells"/> (Heavy / Buoyant scale it,
    /// Pinned stops it): the average collision (+ Might; Heavy doubles the dice) when it would stop early — a pull only
    /// short of the caster —, and Wet when it would end up in water.
    /// </summary>
    private static double ForcedHarm(
        AiContext context, Unit self, Unit unit, int cells, DiceExpression collision, bool toward,
        IReadOnlySet<string> exploits, bool addsMight = true)
    {
        if (Unmovable(unit) || unit.Position == self.Position)
        {
            return 0;
        }

        foreach (var modifier in unit.Conditions.SelectMany(c => c.Definition.Effects).OfType<ForcedMovementModifier>())
        {
            cells = modifier.Apply(cells);
        }

        var direction = toward ? GridDirection.Snap(unit.Position, self.Position) : GridDirection.Snap(self.Position, unit.Position);
        var (path, stopped) = FlowTactics.SlidePath(context, unit, direction, cells);
        var end = path.Count > 0 ? path[^1] : unit.Position;
        var harm = 0.0;
        if (stopped && (!toward || Octagonal.Distance(end, self.Position) > 1))
        {
            var doubled = unit.Conditions.Any(c => c.Definition.Effects.Any(e => e is DoublesCollisionDice));
            var dice = Average(collision) - collision.Bonus;
            harm += ((dice * (doubled ? 2 : 1)) + collision.Bonus + (addsMight ? self.DamageBonus : 0)) * DamageWeight;
        }

        var wet = context.State.Rules.Conditions.Wet.Id;
        if (path.Any(context.State.IsWet))
        {
            harm += ConditionHarm(context, unit, wet, unit.Faction != self.Faction, exploits);
        }

        return harm;
    }

    private static bool Unmovable(Unit unit) =>
        unit.Conditions.Any(c => c.Definition.Effects.Any(e => e is NoForcedMovement));

    /// <summary>
    /// The board part of a cast: oil it ignites (heat on an oiled cell burns the whole connected slick, Rulebook §4.9)
    /// under each unit standing on it; oil it lays under units (a slip, and a combo when its side can set it on fire);
    /// steam from boiling a wet cell over the units in it (Blind).
    /// </summary>
    private static double TerrainValue(
        AiContext context, Unit self, SpellDefinition data, IReadOnlyList<GridPos> cells, IReadOnlySet<string> exploits)
    {
        var state = context.State;
        var value = 0.0;
        if (Heats(data) && cells.Where(c => state.Ground.Has(c, GroundState.Oil)).ToList() is { Count: > 0 } lit)
        {
            var slick = ConnectedOil(context, lit);
            value += state.Units.Where(u => u.IsAlive && !u.IsObject && slick.Contains(u.Position))
                .Sum(u => Side(self, u, IgniteHarm));
        }

        if (data.Effects.Any(e => e is OilEffect))
        {
            var combo = exploits.Contains(OilCombo) ? ComboBonus : 0;
            value += cells.Select(state.UnitAt).OfType<Unit>()
                .Where(u => u.IsAlive && !u.IsObject && u.Id != self.Id && !u.IgnoresGroundStates
                    && !state.Ground.Has(u.Position, GroundState.Oil))
                .Sum(u => Side(self, u, SlipHarm + (u.Faction != self.Faction ? combo : 0)));
        }

        if (data.Effects.Any(e => e is BoilEffect) && cells.Count > 0)
        {
            var blind = state.Rules.Conditions.Blind;
            value += state.Units
                .Where(u => u.IsAlive && !u.IsObject && Octagonal.Distance(u.Position, cells[0]) <= 1
                    && !u.HasCondition(blind.Id))
                .Sum(u => Side(self, u, ConditionValue.Harm(context, blind, u)));
        }

        return value;
    }

    /// <summary>A pseudo condition id in <see cref="Exploits"/>: the caster's side has a heating spell to light oil.</summary>
    private const string OilCombo = "#heat";

    /// <summary>Whether the spell heats what it touches (a heating thermal effect, Quicklime).</summary>
    private static bool Heats(SpellDefinition data) =>
        data.Effects.Any(e => e is ThermalEffect { TargetDelta: > 0 } or QuicklimeEffect);

    private static HashSet<GridPos> ConnectedOil(AiContext context, IEnumerable<GridPos> start)
    {
        var ground = context.State.Ground;
        var seen = new HashSet<GridPos>(start);
        var queue = new Queue<GridPos>(seen);
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    var next = cell.Offset(dx, dy);
                    if (ground.Has(next, GroundState.Oil) && seen.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }
        }

        return seen;
    }

    /// <summary>
    /// Arc Discharge's jumps (Rulebook §14) after a Hit on <paramref name="target"/>: each enemy it would jump to now
    /// (<see cref="Lightning.ChainPath"/>), its jump damage + Might expected with that enemy's odds.
    /// </summary>
    private static double JumpValue(AiContext context, Unit self, AbilityDefinition spell, Unit target)
    {
        var data = spell.Spell!;
        if (data.JumpDamage is not { } jump)
        {
            return 0;
        }

        var (firstHit, _) = context.Odds(spell, target, inArea: false);
        return firstHit * Lightning.ChainPath(context.State, data, self, target)
            .Where(j => j.To.Faction != self.Faction)
            .Sum(j => context.Odds(spell, j.To, inArea: true) is var (hit, graze)
                ? DamageValue(Average(jump) + self.DamageBonus, j.To, hit, graze)
                : 0);
    }

    /// <summary>Drop's shockwave (Rulebook §11): every other enemy within its radius of the landing, rolled like an area.</summary>
    private static double ShockwaveValue(AiContext context, Unit self, AbilityDefinition spell, Unit target)
    {
        if (spell.Spell!.Effects.OfType<DropEffect>().FirstOrDefault() is not { } drop)
        {
            return 0;
        }

        return AiTactics.Enemies(context, self)
            .Where(e => e.Id != target.Id && Octagonal.Distance(e.Position, target.Position) <= drop.Radius)
            .Sum(e => context.Odds(spell, e, inArea: true) is var (hit, graze)
                ? DamageValue(Average(drop.Shockwave), e, hit, graze)
                : 0);
    }

    /// <summary>
    /// What the cast costs the caster: −8 if its thermal consequence would overload it, else 0.5 per point its thermal
    /// moves away from 0 (cost and consequence); 0.2 per Mana, 0.1 per Kinetic, water, stone or rubble cell, 0.5 per
    /// Reagent or spent Charged.
    /// </summary>
    private static double CasterCost(AiContext context, Unit self, AbilityDefinition spell)
    {
        var data = spell.Spell!;
        var transfer = data.Effects.OfType<ThermalTransferEffect>().Sum(t => t.TargetDelta(self.Thermal.Value));
        var consequence = data.CasterThermal - transfer;
        var paid = data.Cost is ThermalAndManaCost thermal ? -thermal.Thermal : 0;
        var before = self.Thermal.Value;
        var cost = !self.Thermal.CanAdd(consequence)
            ? SelfOverloadPenalty
            : CasterThermalWeight * (Math.Abs(before + paid + consequence) - Math.Abs(before));
        var plan = data.Cost.Plan(self, context.State);
        cost += plan.Changes.Sum(c => c.Pool switch
        {
            PoolKind.Mana => -c.Delta * ManaWeight,
            PoolKind.Kinetic => -c.Delta * PoolWeight,
            _ => 0,
        });
        cost += (plan.WaterCells.Count + plan.StoneCells.Count + plan.RubbleCells.Count) * PoolWeight;
        cost += (plan.ReagentItems.Sum(r => r.Count) + (plan.SpentCondition is null ? 0 : 1)) * ReagentWeight;
        return cost;
    }

    /// <summary>
    /// The conditions the caster's side (itself and its living allies) can cash in: a spell's target condition (Detonate,
    /// Shatter, Drop, Flare, Overglow), its conductor and the conditions that conduct (Charged, Wet), a boost condition
    /// (Crush: Heavy); and <see cref="OilCombo"/> when some spell heats.
    /// </summary>
    internal static IReadOnlySet<string> Exploits(AiContext context, Unit self)
    {
        var state = context.State;
        var spells = state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.Faction == self.Faction)
            .SelectMany(u => u.Definition.KnownSpells)
            .Select(a => a.Spell)
            .OfType<SpellDefinition>()
            .ToList();
        var set = new HashSet<string>();
        foreach (var spell in spells)
        {
            if (spell.TargetCondition is { } needed)
            {
                set.Add(needed);
            }

            if (spell.Conductor is { } conductor)
            {
                set.Add(conductor);
                set.UnionWith(state.Rules.Conditions.All
                    .Where(c => c.Effects.Any(e => e is ConductsLightning)).Select(c => c.Id));
            }

            set.UnionWith(spell.Effects.OfType<DamageEffect>().Select(d => d.BoostCondition).OfType<string>());
            if (Heats(spell))
            {
                set.Add(OilCombo);
            }
        }

        return set;
    }

    /// <summary>
    /// Flashpoint's picks (Rulebook §12.3): the wet cells of the area under enemies (their steam blinds them), row then
    /// column, up to the spell's limit; none for other spells.
    /// </summary>
    private static IReadOnlyList<GridPos>? BoilUnderEnemies(AiContext context, Unit self, AbilityDefinition spell, GridPos cell)
    {
        var limit = spell.Spell!.Effects.OfType<ChosenBoilEffect>().Sum(b => b.MaxCells);
        var picks = limit == 0 ? [] : context.ChoosableCells(spell.Id, cell)
            .Where(c => context.State.UnitAt(c) is { } unit && unit.Faction != self.Faction && !unit.IsObject)
            .Take(limit)
            .ToList();
        return picks.Count > 0 ? picks : null;
    }

    /// <summary>A thermal shift on the target: +10 if it would overload it, +2 if it pushes the way it already leans.</summary>
    internal static double ThermalScore(Unit target, int delta) =>
        !target.Thermal.CanAdd(delta) ? OverloadBonus
        : target.Thermal.Value != 0 && Math.Sign(target.Thermal.Value) == Math.Sign(delta) ? LeanBonus
        : 0;

    private static double Average(DiceExpression dice) => (dice.Min + dice.Max) / 2.0;
}
