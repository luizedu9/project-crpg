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
    private const double MarkValue = 1;
    private const double HeatWeight = 0.25;
    private const double AllyHarmWeight = 1.5;
    private const double ComboBonus = 1;
    private const double RefreshWeight = 0.25;
    private const double IgniteHarm = 2.5;
    private const double SlipHarm = 1;
    private const double LoseReactionHarm = 0.5;
    private const double UrgentHealWeight = 1.5;
    private const double ManaWeight = 0.2;
    private const double PoolWeight = 0.1;
    private const double ComponentWeight = 0.5;

    /// <summary>The least a cast must gain (before its cost) to be worth its tokens and resources at all.</summary>
    private const double MinimumGain = 0.5;

    /// <summary>The chance an enemy on an electrified cell is still there to be shocked (Electrify, Rulebook §14).</summary>
    private const double ShockOdds = 0.5;

    /// <summary>The share of a Ball Lightning's strikes expected to find a target (Rulebook §14).</summary>
    private const double OrbOdds = 0.5;

    /// <summary>The chance a unit in a fresh Toxic Cloud is still there when its turn starts (it may walk out).</summary>
    private const double CloudOdds = 0.5;

    /// <summary>A component gained by Refine or Crystallize (Rulebook §16): what it will pay for later.</summary>
    private const double RefillValue = 2.0;

    /// <summary>
    /// Known spells the scorer can value: not reactions, not two-target spells, and none of the effects that need real
    /// planning (Shroud, Distill, Condense, Wind, zone-only spells — Lighten, Press, Slipstream, Hush —, Surge, Swing,
    /// Launch, Juggernaut, Haste, Arc Step, and
    /// Transmutation's board and exchange spells — Transmute, Transpose, Fixation, Exchange, Solidify, Permute).
    /// </summary>
    internal static IEnumerable<AbilityDefinition> ScorableSpells(Unit self) =>
        self.Abilities.Where(a => a.Spell is { } s && !a.IsReaction && !s.SecondTarget && !s.Effects.Any(Unscored)
            && !SpellExecutor.ZoneOnly(s));

    /// <summary>The scorable spells the unit can pay for now without HP (and has loaded shot for, for Fling).</summary>
    internal static List<AbilityDefinition> AffordableSpells(Battle.IReadOnlyBattleState state, Unit self) =>
        ScorableSpells(self)
            .Where(s => s.Spell!.Cost.Plan(self, state) is { IsAffordable: true, CastsWithHp: false }
                && (s.Ammunition is not { } ammo || self.Inventory.HasAmmunition(ammo)))
            .ToList();

    private static bool Unscored(SpellEffect effect) =>
        effect is DarknessEffect or DistillEffect or CondenseEffect or WindEffect or SurgeEffect or ReactionEffect
            or SwingEffect or LaunchEffect or ChargeEffect or RestoreTokensEffect or ArcStepEffect
            or TransmuteEffect or TransposeEffect or FixationEffect or ExchangeEffect or SolidifyEffect or PermuteEffect;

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
                    c.Gain!.Value - CasterCost(context, self, c.spell), self.TokenCost(c.spell, context.State))))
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
    /// on a Hit the heating effect of a Thermite Arrow and Searing Weapon's Fire and heating effect.
    /// </summary>
    internal static double AttackValue(AiContext context, Unit self, Unit target, AbilityDefinition attack)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(attack);
        var (hit, graze) = context.Odds(attack, target, inArea: false);
        var ammo = self.Inventory.AmmunitionFor(attack.Ammunition);
        var damage = Average(attack.Damage) + self.DamageBonus + (ammo?.BonusDamage is { } bonus ? Average(bonus) : 0);
        var exploits = Exploits(context, self);
        var heated = ammo?.OnHit.Count(e => e is HeatingEffect) ?? 0;
        var seared = self.Conditions.SelectMany(c => c.Definition.Effects).OfType<WeaponHeat>().ToList();
        var onHit = ((heated + seared.Count) * HeatingHarm(context, target, true, exploits))
            + (seared.Sum(s => Average(s.Damage)) * DamageWeight);
        return DamageValue(damage, target, hit, graze) + (onHit * hit);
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
        var units = (data.ChoosesUnits ? CellChoices.ChosenUnits(state, self, spell, cell, []) // Levitate, Drop: enemies
                : data.Area is null ? [state.UnitAt(cell)] : cells.Select(state.UnitAt))
            .OfType<Unit>().Where(u => u.IsAlive && !u.IsObject).Distinct()
            .Where(u => !data.EnemiesOnly || u.Faction != self.Faction) // Sweep (Rulebook §10)
            .Where(u => !data.AlliesOnly || u.Faction == self.Faction) // Panacea (Rulebook §16)
            .Where(u => data.AreaCondition is not { } only || u.HasCondition(only)) // an area condition
            .Where(u => data.Area is null || data.Conductor is null || Lightning.Conducts(data, u)) // Grid Collapse (§14)
            .ToList();
        if (data.Area is not null && !data.AlliesOnly && !data.ChoosesUnits && units.Any(u => u.Id == self.Id))
        {
            if (!data.SparesCaster)
            {
                return null; // never caught in its own area
            }

            units.RemoveAll(u => u.Id == self.Id);
        }

        var value = units.Sum(u => Side(self, u, UnitHarm(context, self, spell, u, data.Area is not null, cell, exploits)));
        value += TerrainValue(context, self, data, cells, exploits);
        value += HeatGainValue(context, self, spell, units, cell);
        value += OrbValue(context, self, spell, cell);
        value += ChainValue(context, self, spell, units, exploits);
        if (data.Area is null && !data.ChoosesUnits && units.FirstOrDefault() is { } target
            && target.Faction != self.Faction)
        {
            value += JumpValue(context, self, spell, target);
        }

        value += units.Where(u => u.Faction != self.Faction).Sum(u => ShockwaveValue(context, self, spell, u));

        return value;
    }

    /// <summary>
    /// Ball Lightning on <paramref name="cell"/> (Rulebook §14): each strike at the enemy it would pick now, discounted by
    /// <see cref="OrbOdds"/> (units move before the round ends).
    /// </summary>
    private static double OrbValue(AiContext context, Unit self, AbilityDefinition spell, GridPos cell)
    {
        if (spell.Spell!.Effects.OfType<BallLightningEffect>().FirstOrDefault() is not { } orb
            || Electricity.OrbTarget(context.State, self, spell.Spell, cell, orb.Radius) is not { } target)
        {
            return 0;
        }

        var (hit, graze) = context.Odds(spell, target, inArea: false);
        return DamageValue(Average(orb.Damage) + self.DamageBonus, target, hit, graze) * orb.Strikes * OrbOdds;
    }

    /// <summary>
    /// Chain Reaction (Rulebook §16): each enemy in the area that would gain a chemical condition another enemy there holds
    /// now, by its Hit odds.
    /// </summary>
    private static double ChainValue(
        AiContext context, Unit self, AbilityDefinition spell, IReadOnlyList<Unit> units, IReadOnlySet<string> exploits)
    {
        if (!spell.Spell!.Effects.Any(e => e is ChainReactionEffect))
        {
            return 0;
        }

        var enemies = units.Where(u => u.Faction != self.Faction).ToList();
        var spread = Chemistry.ChemicalStates(context.State, enemies);
        return enemies.Sum(u => spread.Sum(id => ConditionHarm(context, u, id, hostile: true, exploits))
            * context.Odds(spell, u, inArea: true).Hit);
    }

    /// <summary>Harm to an enemy counts as is; harm to an ally (or the caster) counts 1.5 times against; a benefit to it once.</summary>
    private static double Side(Unit self, Unit unit, double harm) =>
        unit.Faction != self.Faction ? harm : harm > 0 ? -AllyHarmWeight * harm : -harm;

    /// <summary>
    /// The expected harm of <paramref name="spell"/> to one <paramref name="unit"/> (negative = a benefit): damage (Crush's
    /// boosted dice, Momentum Strike's previewed dice, Gravity Well, Drop, Quicklime's extra Fire on a Wet unit, Flame
    /// Line's burn, collisions of shoves, pulls and slides), heating and chilling effects (<see cref="HeatingHarm"/>,
    /// <see cref="ChillingHarm"/>), conditions (with a combo bonus when the caster's side can exploit them), removed
    /// conditions (Siphon Heat's too), healing and a lost reaction.
    /// </summary>
    private static double UnitHarm(
        AiContext context, Unit self, AbilityDefinition spell, Unit unit, bool inArea, GridPos cell, IReadOnlySet<string> exploits)
    {
        var data = spell.Spell!;
        var state = context.State;
        if (data.Effects.Any(e => e is VaporizeEffect) && !state.IsWet(unit.Position)
            && !state.Ground.Has(unit.Position, GroundState.Ice))
        {
            return 0; // Vaporize scalds only the units on the water and ice it boils (Rulebook §13)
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
                    damage += Average(d.DiceFor(unit)) + (d.AddsMight ? self.DamageBonus : 0)
                        + (ammo?.BonusDamage is { } b ? Average(b) : 0);
                    break;
                case MomentumStrikeEffect:
                    damage += context.PreviewAverageDamage(spell, unit.Position);
                    break;
                case WeaponStrikeEffect when Battle.OpportunityAttacks.MeleeWeaponAttack(self, state.Rules) is { } weapon:
                    damage += Average(weapon.Damage) + self.DamageBonus; // Sweep: one blow each (Rulebook §10)
                    break;
                case GravityWellEffect { Damage: { } drawn } when unit.Position != cell && !Unmovable(unit):
                    damage += Average(drawn) + self.DamageBonus;
                    break;
                case DropEffect drop:
                    damage += Average(unit.HasCondition(drop.HeavyCondition) ? drop.HeavyDamage : drop.Damage) + self.DamageBonus;
                    break;
                case ShatterBonusEffect shatter when unit.HasCondition(shatter.Condition):
                    damage += Average(shatter.Bonus); // Crush on a Frostbitten unit (Rulebook §11)
                    break;
                case QuicklimeEffect q when unit.HasCondition(q.WetCondition):
                    damage += Average(q.FireDamage);
                    harm += HeatingHarm(context, unit, hostile, exploits) * hit;
                    break;
                case HeatingEffect:
                    harm += HeatingHarm(context, unit, hostile, exploits) * hit; // a Graze applies no condition (§9.6)
                    break;
                case ChillingEffect:
                    harm += ChillingHarm(context, unit, hostile, exploits) * hit;
                    break;
                case BurnCellsEffect { BurnsNow: true }: // Flame Line: the burning effect at once (Rulebook §12)
                    damage += Average(state.Rules.Terrain.BurningDamage);
                    harm += HeatingHarm(context, unit, hostile, exploits);
                    break;
                case SiphonHeatEffect when unit.HasCondition(state.Rules.Conditions.Overheated.Id):
                    harm -= ConditionHarm(context, unit, state.Rules.Conditions.Overheated.Id, hostile, exploits);
                    break;
                case SiphonHeatEffect when unit.HasCondition(state.Rules.Conditions.Scorched.Id):
                    harm -= MarkValue + Combo(state.Rules.Conditions.Scorched.Id, hostile, exploits);
                    break;
                case SiphonHeatEffect when state.Ground.Has(unit.Position, GroundState.Burning):
                    harm -= IgniteHarm; // its fire goes out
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
                case ApplyConditionEffect c:
                    harm += ConditionHarm(context, unit, c.ConditionId, hostile, exploits) * hit;
                    break;
                case RemoveConditionEffect r when unit.HasCondition(r.ConditionId):
                    harm -= ConditionValue.Harm(context, state.Rules.Conditions.Get(r.ConditionId), unit) * (r.OnGraze ? hit + graze : hit);
                    break;
                case HealingEffect h when unit.MaxHp - unit.Hp is var missing and > 0:
                    harm -= Math.Min(Average(h.Amount) + self.Attributes.Might, missing) * DamageWeight
                        * (unit.Hp * 2 <= unit.MaxHp ? UrgentHealWeight : 1);
                    break;
                case LoseReactionEffect:
                    harm += LoseReactionHarm * hit;
                    break;
                case GainComponentEffect g when unit.Id == self.Id && Chemistry.CanGain(self, g.Component):
                    harm -= RefillValue * g.Amount; // Refine, Crystallize (Rulebook §16)
                    break;
                case ElectrifyEffect e when !unit.IgnoresGroundStates: // shocked when its turn starts there (§14)
                    damage += Average(e.Damage) * ShockOdds;
                    harm += ConditionHarm(context, unit, state.Rules.Conditions.Charged.Id, hostile, exploits) * ShockOdds;
                    break;
            }
        }

        // grounding (Rulebook §9.7): a Hit on a Charged unit spends its Charged and heats it
        if (data.IsGrounding && unit.HasCondition(state.Rules.Conditions.Charged.Id) && !Lightning.Shields(self, unit))
        {
            harm += (HeatingHarm(context, unit, hostile, exploits)
                - ConditionValue.Harm(context, state.Rules.Conditions.Charged, unit)) * hit;
        }

        harm += (ammo?.OnHit.Count(e => e is HeatingEffect) ?? 0) * HeatingHarm(context, unit, hostile, exploits) * hit;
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
            + Combo(conditionId, hostile, exploits);
        return !unit.HasCondition(conditionId) ? harm : harm > 0 ? harm * RefreshWeight : 0;
    }

    private static double Combo(string conditionId, bool hostile, IReadOnlySet<string> exploits) =>
        hostile && exploits.Contains(conditionId) ? ComboBonus : 0;

    /// <summary>
    /// A heating effect on <paramref name="unit"/> (Rulebook §9.6), as harm: Scorched → an overload (its Fire, Overheated);
    /// Chilled → the mark ends (a loss to whoever set it up); else Scorched (<see cref="MarkValue"/>, plus a combo when the
    /// side can heat it again). Removing Wet counts against; Activation's Chemical damage on a poisoned or corroded unit
    /// counts for. Objects have no temperature.
    /// </summary>
    internal static double HeatingHarm(AiContext context, Unit unit, bool hostile, IReadOnlySet<string> exploits)
    {
        ArgumentNullException.ThrowIfNull(context);
        var conditions = context.State.Rules.Conditions;
        if (unit.IsObject)
        {
            return 0;
        }

        var harm = unit.HasCondition(conditions.Scorched.Id)
            ? Overload(context, unit, conditions.Scorched.Id, conditions.Overheated.Id, hostile, exploits)
            : unit.HasCondition(conditions.Chilled.Id) ? -MarkValue
            : MarkValue + Combo(conditions.Scorched.Id, hostile, exploits);
        if (unit.HasCondition(conditions.Wet.Id))
        {
            harm -= ConditionValue.Harm(context, conditions.Wet, unit) + Combo(conditions.Wet.Id, hostile, exploits);
        }

        if (unit.Conditions.Any(c => c.Definition.Chemical))
        {
            harm += Average(context.State.Rules.Magic.ActivationDamage) * DamageWeight; // Activation (§9.9)
        }

        return harm;
    }

    /// <summary>
    /// A chilling effect on <paramref name="unit"/> (Rulebook §9.6), as harm: Chilled, or Wet without Scorched (it applies
    /// twice) → an overload (its Ice, Frostbite); Scorched → the mark ends; else Chilled (<see cref="MarkValue"/>, plus a
    /// combo when the side can chill it again).
    /// </summary>
    private static double ChillingHarm(AiContext context, Unit unit, bool hostile, IReadOnlySet<string> exploits)
    {
        var conditions = context.State.Rules.Conditions;
        var scorched = unit.HasCondition(conditions.Scorched.Id);
        var wet = unit.HasCondition(conditions.Wet.Id);
        return unit.IsObject ? 0
            : unit.HasCondition(conditions.Chilled.Id) || (wet && !scorched)
                ? Overload(context, unit, conditions.Chilled.Id, conditions.Frostbite.Id, hostile, exploits)
            : scorched ? (wet ? 0 : -MarkValue) // Wet: Scorched ends, then Chilled
            : MarkValue + Combo(conditions.Chilled.Id, hostile, exploits);
    }

    /// <summary>
    /// An overload's harm: its average damage and the condition it leaves (Overheated or Frostbite), plus what the
    /// <paramref name="mark"/> it spends was worth (<see cref="MarkValue"/> and its combo) — cashing a mark in beats setting
    /// a new one.
    /// </summary>
    private static double Overload(
        AiContext context, Unit unit, string mark, string result, bool hostile, IReadOnlySet<string> exploits) =>
        (Average(context.State.Rules.Magic.OverloadDamage) * DamageWeight)
        + ConditionHarm(context, unit, result, hostile, exploits)
        + MarkValue + Combo(mark, hostile, exploits);

    /// <summary>
    /// The Heat the cast gives its caster (Rulebook §9.5): a gain per unit reached with the Hit and Graze chances (no roll:
    /// in full), up to the spell's cap and the caster's room; Siphon Heat's gain from what is on its cell. Worth
    /// <see cref="HeatWeight"/> a point, and only to a caster that has a spell paying Heat.
    /// </summary>
    private static double HeatGainValue(
        AiContext context, Unit self, AbilityDefinition spell, IReadOnlyList<Unit> units, GridPos cell)
    {
        var data = spell.Spell!;
        if (!self.HasPool(PoolKind.Heat) || self.Heat.Value >= self.Heat.Max
            || !self.KnownSpells.Any(s => s.Spell?.Cost is ResourceAndManaCost { Kind: EnergyKind.Heat }))
        {
            return 0;
        }

        var gain = 0.0;
        foreach (var heat in data.Effects.OfType<GainHeatEffect>())
        {
            var each = units.Sum(u => context.Odds(spell, u, data.Area is not null) is var (hit, graze)
                ? (hit + graze) * heat.Hit // a Graze gains the full amount (Rulebook §9.5)
                : 0);
            gain += (heat.Max > 0 ? Math.Min(each, heat.Max) : each) + heat.Fixed;
        }

        var conditions = context.State.Rules.Conditions;
        foreach (var siphon in data.Effects.OfType<SiphonHeatEffect>())
        {
            gain += context.State.UnitAt(cell) is { IsObject: false } unit && unit.HasCondition(conditions.Overheated.Id)
                ? siphon.OverheatedHeat
                : siphon.Heat;
        }

        return Math.Min(gain, self.Heat.Max - self.Heat.Value) * HeatWeight;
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
        var (path, stopped) = SlidePath(context, unit, direction, cells);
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

        if (data.Effects.Any(e => e is BurnCellsEffect))
        {
            // Flame Line and Inferno: the units left standing in the fire burn again at their turn start (Rulebook §4.9)
            value += cells.Where(c => !state.Ground.Has(c, GroundState.Burning) && !state.Ground.Has(c, GroundState.Oil))
                .Select(state.UnitAt).OfType<Unit>()
                .Where(u => u.IsAlive && !u.IsObject && u.Id != self.Id && !u.IgnoresGroundStates)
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

        if (data.Effects.Any(e => e is ToxicCloudEffect))
        {
            // Toxic Cloud: Poisoned when their turn starts inside, if they haven't walked out (Rulebook §4.9)
            var poisoned = state.Rules.Conditions.Poisoned.Id;
            value += cells.Select(state.UnitAt).OfType<Unit>()
                .Where(u => u.IsAlive && !u.IsObject && u.Id != self.Id)
                .Sum(u => Side(self, u, ConditionHarm(context, u, poisoned, u.Faction != self.Faction, exploits) * CloudOdds));
        }

        return value;
    }

    /// <summary>A pseudo condition id in <see cref="Exploits"/>: the caster's side has a heating spell to light oil.</summary>
    private const string OilCombo = "#heat";

    /// <summary>Whether the spell heats what it touches (a heating effect, Quicklime, fire on the cells).</summary>
    private static bool Heats(SpellDefinition data) =>
        Temperature.Heats(data.Effects) || data.Effects.Any(e => e is QuicklimeEffect or BurnCellsEffect);

    /// <summary>Whether the spell chills what it touches (Ice spells).</summary>
    private static bool Chills(SpellDefinition data) => data.Effects.Any(e => e is ChillingEffect);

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
    /// What the cast costs the caster: 0.2 per Mana, 0.25 per Heat, 0.1 per Kinetic, water or stone cell, 0.5 per
    /// component or spent Charged.
    /// </summary>
    private static double CasterCost(AiContext context, Unit self, AbilityDefinition spell)
    {
        var data = spell.Spell!;
        var plan = data.Cost.Plan(self, context.State);
        var cost = plan.Changes.Sum(c => c.Pool switch
        {
            PoolKind.Mana => -c.Delta * ManaWeight,
            PoolKind.Heat => -c.Delta * HeatWeight,
            PoolKind.Kinetic => -c.Delta * PoolWeight,
            PoolKind.Catalyst or PoolKind.Solvent or PoolKind.Precipitate => -c.Delta * ComponentWeight,
            _ => 0,
        });
        cost += plan.SpentConditions.Count * ComponentWeight;
        return cost;
    }

    /// <summary>
    /// The conditions the caster's side (itself and its living allies) can cash in: a spell's target condition (Detonate,
    /// Shatter, Drop, Flare, Blinding Flash), its conductor and the conditions that conduct (Charged, Wet), a boost condition
    /// (Crush: Heavy), an area's required condition (e.g. Scorched); Scorched and <see cref="OilCombo"/> when
    /// some spell heats, Chilled when some spell chills.
    /// </summary>
    internal static IReadOnlySet<string> Exploits(AiContext context, Unit self)
    {
        var state = context.State;
        var spells = state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.Faction == self.Faction)
            .SelectMany(u => u.KnownSpells)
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
            if (spell.AreaCondition is { } gathered)
            {
                set.Add(gathered);
            }

            if (Heats(spell))
            {
                set.Add(OilCombo);
                set.Add(state.Rules.Conditions.Scorched.Id);
            }

            if (Chills(spell))
            {
                set.Add(state.Rules.Conditions.Chilled.Id);
            }
        }

        return set;
    }

    /// <summary>
    /// Flashpoint's picks (Rulebook §12): the wet cells of the area under enemies (their steam blinds them), row then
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

    private static double Average(DiceExpression dice) => (dice.Min + dice.Max) / 2.0;

    /// <summary>The cells <paramref name="unit"/> would slide onto (start excluded) and whether it would stop early.</summary>
    private static (List<GridPos> Path, bool Stopped) SlidePath(AiContext context, Unit unit, (int Dx, int Dy) d, int cells)
    {
        var path = new List<GridPos>();
        var current = unit.Position;
        while (path.Count < cells)
        {
            var next = current.Offset(d.Dx, d.Dy);
            if (!GridDirection.CanStep(context.State.Map, current, d.Dx, d.Dy)
                || context.State.UnitAt(next) is { } other && other.Id != unit.Id)
            {
                return (path, true);
            }

            current = next;
            path.Add(current);
        }

        return (path, false);
    }
}
