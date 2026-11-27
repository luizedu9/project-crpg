using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// Caster brain (PROJECT_SPEC §4.8) for units that fight with spells: it uses the spells that target an enemy
/// and deal damage or shift thermal (Thermal Bolt, Ice Grasp, Detonate, Shatter, Thermal Transfer; Push is not used yet).
/// 1. Action spent → end turn.
/// 2. A cast is valid now → cast the best one (<see cref="Score"/>): overloading a target first, then pushing a target
///    further the way its thermal already leans, more damage, not overloading itself and keeping its own thermal near
///    0; ties go to the lowest-HP, then nearest target, then spell order. Thermal Bolt hits at 2–6 and Ice Grasp only
///    adjacent, so next to an enemy it grasps.
/// 3. Otherwise move to the reachable cell that gives range + LOS for an affordable spell (least movement, then farthest
///    from enemies), else approach the cheapest one.
/// 4. No affordable spell at all → walk to water when a water spell lacks only that (Flow), else <see cref="MeleeBrain"/>.
/// 5. Action spent → Draw Water under an enemy if it can (bonus action), else end turn. Area casts (Flashpoint, Cone of
///    Cold, Gust, Tidal Wave) also score their slides and soaks (<see cref="FlowTactics.AreaScore"/>) and need a positive score.
/// </summary>
public sealed class CasterBrain : IAiBrain
{
    private const double OverloadBonus = 10;
    private const double LeanBonus = 2;
    private const double DamageWeight = 0.5;
    private const double SelfOverloadPenalty = 8;
    private const double CasterThermalWeight = 0.5;
    private const double ConditionBonus = 2;
    private static readonly MeleeBrain Fallback = new();

    /// <inheritdoc />
    public ICommand ChooseNext(AiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var self = context.Self;
        if (self.Resources.Tokens < 1)
        {
            return new EndTurnCommand(self.Id);
        }

        var affordable = AffordableSpells(context.State, self);
        if (affordable.Count == 0)
        {
            return FlowTactics.MoveToWater(context, self) ?? Fallback.ChooseNext(context);
        }

        return BestCast(context, self, affordable)
            ?? AiTactics.MoveToFire(context, self, affordable.Where(s => s.Spell!.Area is null).ToList())
            ?? FlowTactics.MoveToWater(context, self)
            ?? FlowTactics.DrawWaterUnderEnemy(context, self)
            ?? new EndTurnCommand(self.Id);
    }

    /// <summary>
    /// Known spells the brain uses: enemy-targeted with a damage or thermal effect, or a Thermal Transfer (cast on
    /// enemies only).
    /// </summary>
    internal static IEnumerable<AbilityDefinition> OffensiveSpells(Unit self) =>
        self.Abilities.Where(a => a.Spell is { } spell
            && (((a.TargetRule == TargetRule.Enemy || spell.Area is not null)
                    && spell.Effects.Any(e => e is DamageEffect or ThermalEffect))
                || (spell.Area is not null && spell.Effects.Any(e => e is SlideEffect))
                || spell.Effects.Any(e => e is ThermalTransferEffect)));

    /// <summary>The offensive spells the unit can pay for now (and has loaded shot for, for Fling).</summary>
    internal static List<AbilityDefinition> AffordableSpells(Battle.IReadOnlyBattleState state, Unit self) =>
        OffensiveSpells(self)
            .Where(s => s.Spell!.Cost.Plan(self, state) is { IsAffordable: true, CastsWithHp: false }
                && (s.Ammunition is not { } ammo || self.Inventory.HasAmmunition(ammo)))
            .ToList();

    /// <summary>
    /// The best valid cast now and its score: single-target casts on enemies (<see cref="Score"/>) and area casts
    /// (<see cref="AreaScore"/>); an area wins only with a strictly higher score. Null when none is valid.
    /// </summary>
    internal static (ICommand Command, double Score)? BestScoredCast(
        AiContext context, Unit self, IReadOnlyList<AbilityDefinition> spells)
    {
        var single = BestSingleCast(context, self, spells.Where(s => s.Spell!.Area is null).ToList());
        var area = BestAreaCast(context, self, spells.Where(s => s.Spell!.Area is not null).ToList());
        return area is { } a && (single is not { } s || a.Score > s.Score) ? area : single;
    }

    /// <summary>
    /// The best area cast (PROJECT_SPEC §4.8): over every valid target cell, only cells whose area catches at least one
    /// enemy and no ally (the caster included); ties → the earlier cell (row, then column), then spell order.
    /// </summary>
    private static (ICommand Command, double Score)? BestAreaCast(
        AiContext context, Unit self, IReadOnlyList<AbilityDefinition> spells) =>
        spells
            .SelectMany((spell, order) => context.TargetCells(spell.Id).Select(cell => (spell, order, cell)))
            .Select(c => (c.spell, c.order, c.cell,
                Units: context.AreaCells(c.spell.Id, c.cell)
                    .Select(context.State.UnitAt).OfType<Unit>().Distinct().ToList()))
            .Where(c => c.Units.Any(u => u.Faction != self.Faction && !u.IsObject)
                && c.Units.All(u => u.Faction != self.Faction))
            .Select(c => (c.order, c.cell,
                Command: (ICommand)new UseAbilityCommand(
                    self.Id, c.spell.Id, c.cell, Chosen: BoilUnderEnemies(context, self, c.spell, c.cell)),
                Score: AreaScore(self, c.Units, c.spell)
                    + FlowTactics.AreaScore(context, self, c.cell, c.Units, c.spell.Spell!)))
            .Where(c => c.Score > 0)
            .OrderByDescending(c => c.Score)
            .ThenBy(c => c.cell.Y)
            .ThenBy(c => c.cell.X)
            .ThenBy(c => c.order)
            .Select(c => ((ICommand Command, double Score)?)(c.Command, c.Score))
            .FirstOrDefault();

    /// <summary>
    /// Flashpoint's picks (Rulebook §12.3): the wet cells of the area under enemies (their steam blinds them), row then
    /// column, up to the spell's limit; none for other spells.
    /// </summary>
    private static IReadOnlyList<GridPos>? BoilUnderEnemies(
        AiContext context, Unit self, AbilityDefinition spell, GridPos cell)
    {
        var limit = spell.Spell!.Effects.OfType<ChosenBoilEffect>().Sum(b => b.MaxCells);
        var picks = limit == 0 ? [] : context.ChoosableCells(spell.Id, cell)
            .Where(c => context.State.UnitAt(c) is { } unit && unit.Faction != self.Faction && !unit.IsObject)
            .Take(limit)
            .ToList();
        return picks.Count > 0 ? picks : null;
    }

    /// <summary>
    /// An area cast on <paramref name="units"/>: the sum, over the enemies, of the thermal scores and +0.5 per point of
    /// average damage, minus the caster's own thermal (−8 if a consequence paid once per unit would overload it, else
    /// −0.5 per point away from 0 after the thermal cost and consequence).
    /// </summary>
    internal static double AreaScore(Unit self, IReadOnlyList<Unit> units, AbilityDefinition spell)
    {
        var data = spell.Spell ?? throw new ArgumentException($"'{spell.Id}' is not a spell.", nameof(spell));
        var damage = data.Effects.OfType<DamageEffect>().Sum(d => (d.Damage.Min + d.Damage.Max) / 2.0) * DamageWeight;
        var score = units.Where(u => u.Faction != self.Faction && !u.IsObject)
            .Sum(u => damage + data.Effects.OfType<ThermalEffect>().Sum(t => ThermalScore(u, t.TargetDelta)));
        var consequence = data.CasterThermal * units.Count;
        return !self.Thermal.CanAdd(consequence)
            ? score - SelfOverloadPenalty
            : score - (Math.Abs(self.Thermal.Value + PaidThermal(data) + consequence) * CasterThermalWeight);
    }

    private static (ICommand Command, double Score)? BestSingleCast(
        AiContext context, Unit self, IReadOnlyList<AbilityDefinition> spells) =>
        AiTactics.Enemies(context, self)
            .OrderBy(e => e.Hp)
            .ThenBy(e => Octagonal.Distance(self.Position, e.Position))
            .ThenBy(e => e.Id.Value, StringComparer.Ordinal)
            .SelectMany((target, rank) => spells.Select((spell, order) => (target, spell, rank, order)))
            .Select(c => (c.target, c.spell, c.rank, c.order,
                Command: new UseAbilityCommand(self.Id, c.spell.Id, c.target.Position)))
            .Where(c => context.Validate(c.Command).IsValid)
            .Select(c => (c.rank, c.order, c.Command,
                Score: Score(self, c.target, c.spell) + ElectricScore(context, self, c.target, c.spell)))
            .OrderByDescending(c => c.Score)
            .ThenBy(c => c.rank)
            .ThenBy(c => c.order)
            .Select(c => ((ICommand Command, double Score)?)(c.Command, c.Score))
            .FirstOrDefault();

    private static ICommand? BestCast(AiContext context, Unit self, IReadOnlyList<AbilityDefinition> spells) =>
        BestScoredCast(context, self, spells)?.Command;

    /// <summary>
    /// How good casting <paramref name="spell"/> on <paramref name="target"/> is now (higher is better): +10 when it would
    /// overload the target, +2 when it pushes the target's thermal further the way it already leans, +0.5 per point of
    /// average damage, −8 when its consequence would overload the caster, else −0.5 per point of the caster's thermal
    /// away from 0 afterwards.
    /// </summary>
    internal static double Score(Unit self, Unit target, AbilityDefinition spell)
    {
        var data = spell.Spell ?? throw new ArgumentException($"'{spell.Id}' is not a spell.", nameof(spell));
        var transfer = data.Effects.OfType<ThermalTransferEffect>().Sum(t => t.TargetDelta(self.Thermal.Value));
        var score = data.Effects.OfType<ThermalEffect>().Sum(t => ThermalScore(target, t.TargetDelta))
            + (transfer != 0 ? ThermalScore(target, transfer) : 0);

        var extra = self.Inventory.AmmunitionFor(spell.Ammunition)?.BonusDamage;
        var extraAverage = extra is { } e ? (e.Min + e.Max) / 2.0 : 0;
        score += data.Effects.OfType<DamageEffect>()
            .Sum(d => ((d.Damage.Min + d.Damage.Max) / 2.0) + extraAverage) * DamageWeight;
        var consequence = data.CasterThermal - transfer;
        if (!self.Thermal.CanAdd(consequence))
        {
            return score - SelfOverloadPenalty;
        }

        return score - (Math.Abs(self.Thermal.Value + PaidThermal(data) + consequence) * CasterThermalWeight);
    }

    /// <summary>
    /// The Electric part of a cast's score (PROJECT_SPEC §4.8): +0.5 per point of average damage for each enemy its chain
    /// lightning would jump to (<see cref="Lightning.ChainPath"/>), and +2 when it gives the target a condition it lacks
    /// (Spark's Charged: setting up a chain).
    /// </summary>
    internal static double ElectricScore(AiContext context, Unit self, Unit target, AbilityDefinition spell)
    {
        ArgumentNullException.ThrowIfNull(context);
        var data = spell.Spell ?? throw new ArgumentException($"'{spell.Id}' is not a spell.", nameof(spell));
        var damage = data.Effects.OfType<DamageEffect>().Sum(d => (d.Damage.Min + d.Damage.Max) / 2.0) * DamageWeight;
        var jumped = Lightning.ChainPath(context.State, data, target).Count(j => j.To.Faction != self.Faction);
        var setup = data.Effects.OfType<ApplyConditionEffect>().Any(c => !target.HasCondition(c.ConditionId))
            ? ConditionBonus
            : 0;
        return (jumped * damage) + setup;
    }

    /// <summary>How a thermal cost moves the caster (Flashpoint 4 heat: −4); 0 for spells that pay none.</summary>
    private static int PaidThermal(SpellDefinition data) => data.Cost is ThermalAndManaCost paid ? -paid.Thermal : 0;

    /// <summary>A thermal shift on the target: +10 if it would overload it, +2 if it pushes the way it already leans.</summary>
    internal static double ThermalScore(Unit target, int delta) =>
        !target.Thermal.CanAdd(delta) ? OverloadBonus
        : target.Thermal.Value != 0 && Math.Sign(target.Thermal.Value) == Math.Sign(delta) ? LeanBonus
        : 0;

    /// <summary>
    /// A weapon attack scored like a cast (the ranged brain compares them): +0.5 per point of average dice damage (with
    /// the loaded ammunition's bonus dice), plus its ammunition's on-hit heat as a thermal shift (<see cref="ThermalScore"/>).
    /// </summary>
    internal static double AttackScore(Unit self, Unit target, AbilityDefinition attack)
    {
        ArgumentNullException.ThrowIfNull(self);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(attack);
        var ammo = self.Inventory.AmmunitionFor(attack.Ammunition);
        var extra = ammo?.BonusDamage is { } e ? (e.Min + e.Max) / 2.0 : 0;
        var score = (((attack.Damage.Min + attack.Damage.Max) / 2.0) + extra) * DamageWeight;
        return score + (ammo?.OnHit.OfType<ThermalEffect>().Sum(t => ThermalScore(target, t.TargetDelta)) ?? 0);
    }
}
