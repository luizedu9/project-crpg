using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// Caster brain (spec §3.11, MAGIC_SPEC §10) for units that fight with spells: it uses the spells that target an enemy
/// and deal damage or shift thermal (Fire Bolt, Ice Grasp; Push is not used yet).
/// 1. Action spent → end turn.
/// 2. A cast is valid now → cast the best one (<see cref="Score"/>): overloading a target first, then pushing a target
///    further the way its thermal already leans, more damage, not overloading itself and keeping its own thermal near
///    0; ties go to the lowest-HP, then nearest target, then spell order. Fire Bolt hits at 2–6 and Ice Grasp only
///    adjacent, so next to an enemy it grasps.
/// 3. Otherwise move to the reachable cell that gives range + LOS for an affordable spell (least movement, then farthest
///    from enemies), else approach the cheapest one.
/// 4. No affordable spell at all → <see cref="MeleeBrain"/>.
/// </summary>
public sealed class CasterBrain : IAiBrain
{
    private const double OverloadBonus = 10;
    private const double LeanBonus = 2;
    private const double DamageWeight = 0.5;
    private const double SelfOverloadPenalty = 8;
    private const double CasterThermalWeight = 0.5;
    private static readonly MeleeBrain Fallback = new();

    /// <inheritdoc />
    public ICommand ChooseNext(AiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var self = context.Self;
        if (self.Resources.Actions < 1)
        {
            return new EndTurnCommand(self.Id);
        }

        var affordable = OffensiveSpells(self)
            .Where(s => s.Spell!.Cost.Plan(self).IsAffordable
                && (s.Ammunition is not { } ammo || self.Inventory.HasAmmunition(ammo)))
            .ToList();
        if (affordable.Count == 0)
        {
            return Fallback.ChooseNext(context);
        }

        return BestCast(context, self, affordable)
            ?? AiTactics.MoveToFire(context, self, affordable)
            ?? new EndTurnCommand(self.Id);
    }

    /// <summary>Known spells the brain uses: enemy-targeted, with a damage or thermal effect.</summary>
    internal static IEnumerable<AbilityDefinition> OffensiveSpells(Unit self) =>
        self.Abilities.Where(a => a.Spell is { } spell
            && a.TargetRule == TargetRule.Enemy
            && spell.Effects.Any(e => e is DamageEffect or ThermalEffect));

    private static ICommand? BestCast(AiContext context, Unit self, IReadOnlyList<AbilityDefinition> spells) =>
        AiTactics.Enemies(context, self)
            .OrderBy(e => e.Hp)
            .ThenBy(e => Octagonal.Distance(self.Position, e.Position))
            .ThenBy(e => e.Id.Value, StringComparer.Ordinal)
            .SelectMany((target, rank) => spells.Select((spell, order) => (target, spell, rank, order)))
            .Select(c => (c.target, c.spell, c.rank, c.order,
                Command: new UseAbilityCommand(self.Id, c.spell.Id, c.target.Position)))
            .Where(c => context.Validate(c.Command).IsValid)
            .OrderByDescending(c => Score(self, c.target, c.spell))
            .ThenBy(c => c.rank)
            .ThenBy(c => c.order)
            .Select(c => (ICommand?)c.Command)
            .FirstOrDefault();

    /// <summary>
    /// How good casting <paramref name="spell"/> on <paramref name="target"/> is now (higher is better): +10 when it would
    /// overload the target, +2 when it pushes the target's thermal further the way it already leans, +0.5 per point of
    /// average damage, −8 when its consequence would overload the caster, else −0.5 per point of the caster's thermal
    /// away from 0 afterwards.
    /// </summary>
    internal static double Score(Unit self, Unit target, AbilityDefinition spell)
    {
        var data = spell.Spell ?? throw new ArgumentException($"'{spell.Id}' is not a spell.", nameof(spell));
        var score = 0.0;
        foreach (var thermal in data.Effects.OfType<ThermalEffect>())
        {
            var delta = thermal.TargetDelta;
            if (!target.Thermal.CanAdd(delta))
            {
                score += OverloadBonus;
            }
            else if (target.Thermal.Value != 0 && Math.Sign(target.Thermal.Value) == Math.Sign(delta))
            {
                score += LeanBonus;
            }
        }

        var extra = self.Inventory.AmmunitionFor(spell.Ammunition)?.BonusDamage;
        var extraAverage = extra is { } e ? (e.Min + e.Max) / 2.0 : 0;
        score += data.Effects.OfType<DamageEffect>()
            .Sum(d => ((d.Damage.Min + d.Damage.Max) / 2.0) + extraAverage) * DamageWeight;
        if (!self.Thermal.CanAdd(data.CasterThermal))
        {
            return score - SelfOverloadPenalty;
        }

        return score - (Math.Abs(self.Thermal.Value + data.CasterThermal) * CasterThermalWeight);
    }
}
