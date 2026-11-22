using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Game.UI;

/// <summary>Player-facing text for tooltips and the action bar; the UI's translation of Core values (spec §6.3).</summary>
public static class TooltipText
{
    /// <summary>Unit summary: name, HP, AC and thermal (MAGIC_SPEC §9).</summary>
    public static string ForUnit(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        var conditions = unit.Conditions.Count > 0 ? $"\n{ForConditions(unit)}" : "";
        return $"{unit.Definition.Name}\nHP {unit.Hp}/{unit.MaxHp} · {ForArmor(unit)} · " +
            $"{ForThermal(unit.Thermal.Value)}\n{ForAttributes(unit)}{conditions}";
    }

    /// <summary>Base AC with the effective values, e.g. <c>AC 12 (melee 13 · ranged 14)</c>.</summary>
    public static string ForArmor(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return $"AC {unit.ArmorClass} (melee {unit.ArmorClassAgainst(Delivery.Melee)} · " +
            $"ranged {unit.ArmorClassAgainst(Delivery.Ranged)})";
    }

    /// <summary>The four attributes, e.g. <c>MIG 3 · FIN 3 · INT 0 · RES 2</c>.</summary>
    public static string ForAttributes(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        var a = unit.Attributes;
        return $"MIG {a.Might} · FIN {a.Finesse} · INT {a.Intellect} · RES {a.Resilience}";
    }

    /// <summary>Active conditions, e.g. <c>Overheated (2 turns): Melee damage dealt is halved.</c>; empty when none.</summary>
    public static string ForConditions(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return string.Join("\n", unit.Conditions.Select(c =>
            $"{c.Definition.Name} ({c.TurnsLeft} {(c.TurnsLeft == 1 ? "turn" : "turns")}): {c.Definition.Description}"));
    }

    /// <summary>Thermal value, e.g. <c>Thermal +2 (hot)</c>.</summary>
    public static string ForThermal(int value) => value switch
    {
        > 0 => $"Thermal +{value} (hot)",
        < 0 => $"Thermal {value} (cold)",
        _ => "Thermal 0",
    };

    /// <summary>Path cost against remaining movement, e.g. <c>4 / 6</c>.</summary>
    public static string ForMove(int cost, int remaining) => $"Move {cost} / {remaining}";

    /// <summary>
    /// Attack or spell preview on <paramref name="target"/>: hit chance (or "No roll" for allies), damage, the spell cost
    /// that would be paid and the target's thermal; or why it is not allowed.
    /// </summary>
    public static string ForAttack(Unit target, AbilityPreview preview)
    {
        var header = $"{target.Definition.Name} · {ForThermal(target.Thermal.Value)}";
        if (!preview.IsValid)
        {
            return $"{header}\n{ForReason(preview.Reason)}";
        }

        var hit = preview.HitChance >= 1 ? "No roll" : $"Hit {Math.Round(preview.HitChance * 100)}%";
        var damage = preview.MaxDamage > 0 ? $" · {preview.MinDamage}–{preview.MaxDamage} dmg" : "";
        var cost = preview.Cost is { } plan ? $"\nCost: Action + {ForCost(plan)}" : "";
        return $"{header}\n{hit}{damage}{cost}";
    }

    /// <summary>What a spell cost would take now, e.g. <c>4 kin</c>, <c>2 heat</c>, <c>4 mana</c>; or why it can't be paid.</summary>
    public static string ForCost(CostPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.IsAffordable ? string.Join(" + ", plan.Changes.Select(ForPoolChange)) : ForReason(plan.Reason);
    }

    /// <summary>A spell's energy cost options, e.g. <c>4 kinetic, otherwise 2 mana</c>.</summary>
    public static string ForCostOptions(EnergyCost cost) => cost switch
    {
        ManaCost c => $"{c.Mana} mana",
        ResourceCost c => $"{c.Amount} {KindName(c.Kind)}",
        ResourceOrManaCost c => $"{c.Amount} {KindName(c.Kind)}, otherwise {c.Mana} mana",
        ResourceAndManaCost c => $"{c.Amount} {KindName(c.Kind)} and {c.Mana} mana",
        _ => cost.ToString() ?? "",
    };

    /// <summary>Full spell description for the action bar tooltip: range, roll, effects, cost options, text.</summary>
    public static string ForSpell(AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        var spell = ability.Spell ?? throw new ArgumentException($"'{ability.Id}' is not a spell.", nameof(ability));
        var range = ability.MinRange == ability.MaxRange ? $"{ability.MaxRange}" : $"{ability.MinRange}–{ability.MaxRange}";
        var effects = string.Join(", ", spell.Effects.Select(e => e switch
        {
            DamageEffect d => $"{d.Damage} damage",
            ThermalEffect t => t.TargetDelta > 0 ? $"target +{t.TargetDelta} heat" : $"target {t.TargetDelta} heat",
            PushEffect p => $"push {p.Cells} (collision {p.CollisionDamage})",
            _ => e.GetType().Name,
        }));
        var description = ability.Description.Length > 0 ? $"\n{ability.Description}" : "";
        return $"{ability.Name} ({spell.School})\nRange {range} · d20 vs AC against enemies\n{effects}\n" +
            $"Cost: Action + {ForCostOptions(spell.Cost)}{description}";
    }

    /// <summary>Resource summary for the action bar, including the weapon in hand.</summary>
    public static string ForResources(Unit unit) =>
        $"{unit.Definition.Name} ({unit.EquippedWeapon?.Name ?? "unarmed"}) · " +
        $"Move {unit.Resources.MovePoints}/{unit.Definition.Speed} · Action {unit.Resources.Actions}\n" +
        $"Mana {unit.Mana.Value} · Kinetic {unit.Kinetic.Value} · {ForThermal(unit.Thermal.Value)}";

    /// <summary>One-line ability summary, e.g. <c>Throw: ranged 1–6, 1d6 + Might (thrown, weapon lost)</c>.</summary>
    public static string ForAbility(AbilityDefinition ability)
    {
        if (ability.IsSpell)
        {
            return ForSpell(ability);
        }

        var kind = ability.Delivery == Delivery.Melee ? "melee" : "ranged";
        var range = ability.MinRange == ability.MaxRange ? $"{ability.MaxRange}" : $"{ability.MinRange}–{ability.MaxRange}";
        var thrown = ability.ConsumesWeapon ? " (thrown, weapon lost)" : "";
        return $"{ability.Name}: {kind} {range}, {ability.Damage} + Might{thrown}";
    }

    /// <summary>Why a command was refused.</summary>
    public static string ForReason(ValidationReason reason) => reason switch
    {
        ValidationReason.None => "",
        ValidationReason.BattleNotStarted => "The battle has not started",
        ValidationReason.BattleOver => "The battle is over",
        ValidationReason.UnknownUnit => "Unknown unit",
        ValidationReason.UnitDefeated => "Defeated",
        ValidationReason.NotYourTurn => "Not your turn",
        ValidationReason.OutsideMap => "Outside the map",
        ValidationReason.AlreadyThere => "Already there",
        ValidationReason.NotWalkable => "Can't walk there",
        ValidationReason.Occupied => "Occupied",
        ValidationReason.NoMovementLeft => "No movement left",
        ValidationReason.Unreachable => "Out of reach",
        ValidationReason.UnknownAbility => "Unknown ability",
        ValidationReason.NoActionLeft => "No action left",
        ValidationReason.OutOfRange => "Out of range",
        ValidationReason.InvalidTarget => "Not a valid target",
        ValidationReason.NoLineOfSight => "No line of sight",
        ValidationReason.WeaponNotCarried => "Weapon not carried",
        ValidationReason.AlreadyEquipped => "Already in hand",
        ValidationReason.NotEnoughResources => "Not enough resources",
        ValidationReason.TooColdToGiveHeat => "Too cold to give heat",
        ValidationReason.TooHotToGiveCold => "Too hot to give cold",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown validation reason."),
    };

    /// <summary>A paid pool change, e.g. <c>4 kin</c>, <c>2 mana</c>, <c>2 heat</c> (thermal down), <c>2 cold</c> (thermal up).</summary>
    public static string ForPoolChange(PoolChange change) => change.Pool switch
    {
        PoolKind.Mana => $"{-change.Delta} mana",
        PoolKind.Kinetic => $"{-change.Delta} kin",
        PoolKind.Thermal => change.Delta < 0 ? $"{-change.Delta} heat" : $"{change.Delta} cold",
        _ => change.ToString(),
    };

    private static string KindName(EnergyKind kind) => kind switch
    {
        EnergyKind.Kinetic => "kinetic",
        EnergyKind.Heat => "heat",
        EnergyKind.Cold => "cold",
        _ => kind.ToString(),
    };

    private static string Signed(int value) => value < 0 ? $"{value}" : $"+{value}";
}
