using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Items;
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

    /// <summary>Path warning (spec §3.9): <c>Provokes an opportunity attack from Goblin</c> (plural for several).</summary>
    public static string ForOpportunityAttacks(IEnumerable<Unit> reactors)
    {
        var names = reactors.Select(r => r.Definition.Name).ToList();
        return names.Count == 1
            ? $"Provokes an opportunity attack from {names[0]}"
            : $"Provokes opportunity attacks from {string.Join(", ", names)}";
    }

    /// <summary>
    /// Attack or spell preview on <paramref name="target"/>: hit chance (or "No roll" for allies), damage, the spell cost
    /// that would be paid and the target's thermal; or why it is not allowed.
    /// </summary>
    public static string ForAttack(Unit target, AbilityPreview preview, string onHit = "")
    {
        var header = $"{target.Definition.Name} · {ForThermal(target.Thermal.Value)}";
        if (!preview.IsValid)
        {
            return $"{header}\n{ForReason(preview.Reason)}";
        }

        var hit = preview.HitChance >= 1 ? "No roll" : $"Hit {Math.Round(preview.HitChance * 100)}%";
        var damage = preview.MaxDamage > 0 ? $" · {preview.MinDamage}–{preview.MaxDamage} dmg" : "";
        var cost = preview.Cost is { } plan ? $"\nCost: Action + {ForCost(plan)}" : "";
        var extra = onHit.Length > 0 ? $"\n{onHit}" : "";
        return $"{header}\n{hit}{damage}{cost}{extra}";
    }

    /// <summary>
    /// What the loaded ammunition adds on a hit against <paramref name="target"/>, e.g. <c>On hit: thermal +3 (overload!)</c>;
    /// empty when it adds nothing.
    /// </summary>
    public static string ForOnHit(AmmunitionDefinition? ammunition, Unit target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (ammunition is null || ammunition.OnHit.Count == 0)
        {
            return "";
        }

        var parts = ammunition.OnHit.Select(e => e switch
        {
            ThermalEffect t => $"thermal {Signed(t.TargetDelta)}{(target.Thermal.CanAdd(t.TargetDelta) ? "" : " (overload!)")}",
            _ => e.GetType().Name,
        });
        return $"On hit: {string.Join(", ", parts)}";
    }

    /// <summary>Item tooltip: name, kind, where it fits, abilities (weapons) or on-hit effects (ammunition), text.</summary>
    public static string ForItem(ItemDefinition item, int quantity = 1)
    {
        ArgumentNullException.ThrowIfNull(item);
        var count = quantity > 1 ? $" ×{quantity}" : "";
        var fits = item.IsEquippable ? $"Fits: {string.Join(", ", item.Slots.Select(ForSlot))}" : "Can't be equipped";
        var details = item switch
        {
            WeaponDefinition w => (w.TwoHanded ? "Two-handed\n" : "") + string.Join("\n", w.Abilities.Select(ForAbility)),
            AmmunitionDefinition a => $"{a.AmmoType}" + (a.BonusDamage is { } bonus ? $" · +{bonus} damage" : "")
                + (a.OnHit.Count > 0 ? $" · on hit: {string.Join(", ", a.OnHit.Select(OnHitText))}"
                    : a.BonusDamage is null ? " · no extra effect" : ""),
            ConsumableDefinition c => string.Join(", ", c.Effects.Select(ConsumableEffectText)) + UseCostText(c.Cost),
            _ => "",
        };
        var description = item.Description.Length > 0 ? $"\n{item.Description}" : "";
        return $"{item.Name}{count} ({item.Category})\n{fits}\n{details}{description}";
    }

    /// <summary>Slot name for the UI, e.g. <c>Right hand</c>, <c>Ring 1</c>.</summary>
    public static string ForSlot(EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.RightHand => "Right hand",
        EquipmentSlot.LeftHand => "Left hand",
        EquipmentSlot.Ring1 => "Ring 1",
        EquipmentSlot.Ring2 => "Ring 2",
        _ => slot.ToString(),
    };

    /// <summary>The loaded ammunition, e.g. <c>Arrow ×20</c>, or <c>no ammunition</c>.</summary>
    public static string ForAmmunition(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return unit.EquippedAmmunition is { } stack ? $"{stack.Item.Name} ×{stack.Quantity}" : "no ammunition";
    }

    private static string OnHitText(SpellEffect effect) => effect switch
    {
        ThermalEffect t => $"thermal {Signed(t.TargetDelta)}",
        _ => effect.GetType().Name,
    };

    /// <summary>What a spell cost would take now, e.g. <c>2 mana</c>, <c>4 kin + 1 mana</c>; or why it can't be paid.</summary>
    public static string ForCost(CostPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.IsAffordable ? string.Join(" + ", plan.Changes.Select(ForPoolChange)) : ForReason(plan.Reason);
    }

    /// <summary>A spell's energy cost, e.g. <c>2 mana</c> or <c>4 kinetic and 1 mana</c>.</summary>
    public static string ForCostOptions(EnergyCost cost) => cost switch
    {
        ManaCost c => $"{c.Mana} mana",
        ResourceAndManaCost c => $"{c.Amount} {KindName(c.Kind)} and {c.Mana} mana",
        _ => cost.ToString() ?? "",
    };

    /// <summary>A spell's consequence on its caster, e.g. <c>your thermal −2 (cools you)</c>; empty when none.</summary>
    public static string ForConsequence(SpellDefinition spell)
    {
        ArgumentNullException.ThrowIfNull(spell);
        return spell.CasterThermal switch
        {
            < 0 => $"Afterwards: your thermal {spell.CasterThermal} (cools you; past the limit you overload)",
            > 0 => $"Afterwards: your thermal +{spell.CasterThermal} (warms you; past the limit you overload)",
            _ => "",
        };
    }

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
            WallEffect w => $"raise a {w.Name} on up to 3 cells in front of you ({w.MaxHp} HP, thermal "
                + $"{w.StartThermal}, warms {Signed(w.ThermalPerRound)} per round, melts at {w.MeltThermal})",
            _ => e.GetType().Name,
        }));
        var description = ability.Description.Length > 0 ? $"\n{ability.Description}" : "";
        var consequence = spell.CasterThermal != 0 ? $"\n{ForConsequence(spell)}" : "";
        var kind = ability.Delivery == Delivery.Melee ? "melee" : "ranged";
        var ammo = ability.Ammunition is { } type ? $" + one {type.ToString().ToLowerInvariant()} (hit or miss)" : "";
        var requirement = spell.ThermalAtMost is { } coldest ? $"\nRequires your thermal ≤ {coldest}" : "";
        return $"{ability.Name} ({spell.School}, {kind})\nRange {range} · d20 vs AC against enemies\n{effects}\n" +
            $"Cost: Action + {ForCostOptions(spell.Cost)}{ammo}{requirement}{consequence}{description}";
    }

    /// <summary>The weapon in hand, with the ammunition when it shoots, e.g. <c>Shortbow · Arrow ×20</c>.</summary>
    public static string ForWeapon(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (unit.EquippedWeapon is not { } weapon)
        {
            return "unarmed";
        }

        return weapon.Abilities.Any(a => a.Ammunition is not null) ? $"{weapon.Name} · {ForAmmunition(unit)}" : weapon.Name;
    }

    /// <summary>One-line ability summary, e.g. <c>Throw: ranged 1–6, 1d6 + Might (thrown, weapon lost)</c>.</summary>
    public static string ForAbility(AbilityDefinition ability)
    {
        if (ability.IsSpell)
        {
            return ForSpell(ability);
        }

        var kind = ability.Delivery == Delivery.Melee ? "melee" : "ranged";
        var range = ability.MinRange == ability.MaxRange ? $"{ability.MaxRange}" : $"{ability.MinRange}–{ability.MaxRange}";
        var thrown = ability.ConsumesWeapon ? " (thrown, weapon lost)"
            : ability.Ammunition is { } ammo ? $" (spends one {ammo.ToString().ToLowerInvariant()})"
            : "";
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
        ValidationReason.NoBonusActionLeft => "No bonus action left",
        ValidationReason.OutOfRange => "Out of range",
        ValidationReason.InvalidTarget => "Not a valid target",
        ValidationReason.NoLineOfSight => "No line of sight",
        ValidationReason.ItemNotCarried => "Not in the bag",
        ValidationReason.AlreadyEquipped => "Already equipped",
        ValidationReason.WrongSlot => "Doesn't fit that slot",
        ValidationReason.HandBlocked => "Blocked by a two-handed weapon",
        ValidationReason.SlotEmpty => "Nothing equipped there",
        ValidationReason.NoAmmunition => "No ammunition",
        ValidationReason.NotEnoughResources => "Not enough resources",
        ValidationReason.TooWarm => "Too warm",
        ValidationReason.NotUsable => "Can't be used",
        ValidationReason.NoEffect => "It would do nothing now",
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
        _ => kind.ToString(),
    };

    private static string ConsumableEffectText(ConsumableEffect effect) => effect switch
    {
        RestoreManaEffect m => $"+{m.Mana} mana (up to your max)",
        HealEffect h => $"heals {h.Amount} HP (up to your max)",
        _ => effect.GetType().Name,
    };

    /// <summary>The use cost of a consumable, e.g. <c> · costs the Action</c>; <c> · free</c> when it costs nothing.</summary>
    private static string UseCostText(ItemUseCost cost)
    {
        var parts = new List<string>();
        if (cost.Actions > 0)
        {
            parts.Add(cost.Actions == 1 ? "the Action" : $"{cost.Actions} actions");
        }

        if (cost.BonusActions > 0)
        {
            parts.Add(cost.BonusActions == 1 ? "the bonus action" : $"{cost.BonusActions} bonus actions");
        }

        if (cost.MovePoints > 0)
        {
            parts.Add($"{cost.MovePoints} movement");
        }

        return parts.Count == 0 ? " · free" : $" · costs {string.Join(" and ", parts)}";
    }

    private static string Signed(int value) => value < 0 ? $"{value}" : $"+{value}";
}
