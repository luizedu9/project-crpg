using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Game.UI;

/// <summary>Player-facing text for tooltips and the action bar; the UI's translation of Core values (PROJECT_SPEC §3.3).</summary>
public static class TooltipText
{
    /// <summary>
    /// What hovering a unit shows (PROJECT_SPEC §5): its name only, with a Downed hero's state; a vendor adds "Vendor ·
    /// click to talk", an object (a Stone Wall, a Cryo Barrier) its HP. The full information is the unit sheet
    /// (<see cref="UnitPanel"/>, right-click).
    /// </summary>
    public static string ForUnit(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return unit.IsObject ? $"{unit.Definition.Name}\nHP {unit.Hp}/{unit.MaxHp}"
            : unit.IsVendor ? $"{unit.Definition.Name}\nVendor · click to talk"
            : $"{unit.Definition.Name}{ForDowned(unit)}";
    }

    /// <summary>
    /// A Downed hero's state (Rulebook §3.3), e.g. <c> · Downed, Bleeding 2</c> or <c> · Downed, stabilized (Bleeding
    /// 2)</c>; <c> · Unconscious</c>; empty otherwise.
    /// </summary>
    public static string ForDowned(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return unit.IsUnconscious ? " · Unconscious"
            : !unit.IsDowned ? ""
            : unit.IsStabilized ? $" · Downed, stabilized (Bleeding {unit.Bleeding})"
            : $" · Downed, Bleeding {unit.Bleeding}";
    }

    /// <summary>
    /// The unit sheet's experience line (Rulebook §3.4): a hero's <c>\nLevel 2 · 450 / 900 XP</c> (<c>450 XP</c> at the
    /// highest level), an enemy's <c>\nWorth 75 XP</c>; empty for anyone else.
    /// </summary>
    public static string ForExperience(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return unit.IsHero && !unit.Definition.NeverActs
            ? $"\nLevel {unit.Level} · {unit.Xp}{(unit.XpForNextLevel is { } next ? $" / {next}" : "")} XP"
            : unit.Faction == Faction.Enemy && unit.Definition.XpReward > 0 ? $"\nWorth {unit.Definition.XpReward} XP"
            : "";
    }

    /// <summary>The unit sheet's HP icon (Rulebook §3.2, §3.3).</summary>
    public static string ForHealthIcon(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return $"Health: {unit.Hp} of {unit.MaxHp} HP.\nMaximum HP is base + 3 × Resilience. At 0 HP a unit is " +
            "defeated (a hero goes Downed).";
    }

    /// <summary>The unit sheet's Defense icon (Rulebook §2.2, §3.2).</summary>
    public static string ForDefenseIcon(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        var current = unit.CurrentDefense();
        var note = current == unit.Defense ? "" : $" (base {unit.Defense}; conditions change it now)";
        return $"Defense: {current}{note}.\nAn attack hits on a total of {current} or more and grazes from " +
            $"{current - 4} to {current - 1}. The same against melee and ranged attacks.\n" +
            "10 + armor + shield + natural armor, then Stoneskin, Corroded and reactions.";
    }

    /// <summary>The unit sheet's Stride icon (Rulebook §3.2, §4.3).</summary>
    public static string ForStrideIcon(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return $"Stride: {unit.Stride}.\nMovement points each Stride action (◆) gives. Base + Finesse; heavy armor " +
            "or a tower shield lowers it.";
    }

    /// <summary>
    /// What an attribute does (Rulebook §3.1), with its value: <paramref name="attribute"/> is <c>Might</c>,
    /// <c>Finesse</c>, <c>Intellect</c> or <c>Resilience</c>.
    /// </summary>
    public static string ForAttributeIcon(string attribute, int value) => attribute switch
    {
        "Might" => $"Might {value}.\nAdded to damage and healing. Maximum Kinetic is 8 + Might.",
        "Finesse" => $"Finesse {value}.\nAttack bonus of weapons and most physical abilities. Adds to Stride and " +
            "Initiative (d20 + Finesse).",
        "Intellect" => $"Intellect {value}.\nAttack bonus of the spells that list it. Maximum Mana is base + 2 × " +
            "Intellect.",
        "Resilience" => $"Resilience {value}.\nMaximum HP is base + 3 × Resilience. Thermal limit is 6 + Resilience.",
        _ => throw new ArgumentOutOfRangeException(nameof(attribute), attribute, "Unknown attribute."),
    };

    /// <summary>
    /// A Resistance (positive <paramref name="value"/>) or Vulnerability (negative) icon (Rulebook §2.3), e.g.
    /// <c>Physical Resistance 3: takes 3 less from each Physical hit (never below 0).</c>
    /// </summary>
    public static string ForResistanceIcon(DamageType type, int value) => value >= 0
        ? $"{type} Resistance {value}.\nTakes {value} less damage from each {type} hit (never below 0)."
        : $"{type} Vulnerability {-value}.\nTakes {-value} more damage from each {type} hit.";

    /// <summary>
    /// Active conditions, e.g. <c>Frostbite (2 turns): Its attacks that deal physical damage…</c>, <c>Corruption ×2
    /// (until combat ends): …</c>; empty when none.
    /// </summary>
    public static string ForConditions(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return string.Join("\n", unit.Conditions.Select(c =>
            $"{c.Definition.Name}{(c.Stacks > 1 ? $" ×{c.Stacks}" : "")} ({ForDuration(c)}): {c.Definition.Description}"));
    }

    /// <summary>How long a condition still lasts: <c>2 turns</c>, <c>this turn</c>, <c>until combat ends</c>.</summary>
    public static string ForDuration(Crpg.Core.Conditions.ActiveCondition condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return condition.Definition.UntilCombatEnds ? "until combat ends"
            : condition.TurnsLeft == 0 ? "this turn"
            : $"{condition.TurnsLeft} {(condition.TurnsLeft == 1 ? "turn" : "turns")}";
    }

    /// <summary>Thermal value, e.g. <c>Thermal +2 (hot)</c>.</summary>
    public static string ForThermal(int value) => value switch
    {
        > 0 => $"Thermal +{value} (hot)",
        < 0 => $"Thermal {value} (cold)",
        _ => "Thermal 0",
    };

    /// <summary>
    /// The ground states and area effects on <paramref name="cell"/> (Rulebook §4.9), one line each with the round ends
    /// left, e.g. <c>Oil: walking onto it ends that Stride; heat ignites it</c>, <c>Steam (2 round ends): blocks ranged
    /// lines through it; Blind inside</c>; empty when the cell has none.
    /// </summary>
    public static string ForTerrain(IReadOnlyBattleState state, GridPos cell)
    {
        ArgumentNullException.ThrowIfNull(state);
        var ground = state.Ground.At(cell).Select(g => Line(g.ToString(), state.Ground.RoundsLeft(cell, g), g switch
        {
            GroundState.Water => "wet: makes units Wet; feeds Flow spells; heat boils it into steam",
            GroundState.Ice => "not wet; thaws to water (heat: at once)",
            GroundState.Rubble => "double movement cost; permanent",
            GroundState.Oil => "walking onto it ends that Stride; heat ignites it",
            GroundState.Burning => "entering or starting a turn here: 1d4 Fire and +2 heat; lights within 1",
            _ => "",
        }));
        var effects = state.AreaEffects.At(cell).Select(a => Line(a.ToString(), state.AreaEffects.RoundsLeft(cell, a), a switch
        {
            AreaEffect.Steam => "blocks ranged lines through it; Blind inside",
            AreaEffect.Smoke => "blocks all sight through it; melee unaffected",
            AreaEffect.Darkness => "units outside can't target units inside at range",
            _ => "",
        }));
        return string.Join("\n", ground.Concat(effects));

        static string Line(string name, int? rounds, string text) =>
            rounds is > 0 ? $"{name} ({rounds} round {(rounds == 1 ? "end" : "ends")}): {text}" : $"{name}: {text}";
    }

    /// <summary>Path cost against remaining movement, e.g. <c>4 / 6</c>.</summary>
    public static string ForMove(int cost, StrideWalk walk)
    {
        ArgumentNullException.ThrowIfNull(walk);
        var tokens = walk.StridesStarted == 0 ? "no token" : $"Stride {new string('◆', walk.StridesStarted)}";
        return $"Move {cost} · {tokens} · {walk.After.MovePoints} left";
    }

    /// <summary>Path warning (Rulebook §6.2): <c>Provokes an opportunity attack from Ash-Kin Marauder</c> (plural for several).</summary>
    public static string ForOpportunityAttacks(IEnumerable<Unit> reactors)
    {
        var names = reactors.Select(r => r.Definition.Name).ToList();
        return names.Count == 1
            ? $"Provokes an opportunity attack from {names[0]}"
            : $"Provokes opportunity attacks from {string.Join(", ", names)}";
    }

    /// <summary>
    /// Attack or spell preview on <paramref name="target"/> (Rulebook §2.2): Hit and Graze chances (or "No roll"), damage,
    /// the conditions a Hit gives, the spell cost that would be paid (its tokens first, when <paramref name="ability"/> is
    /// given) and the target's thermal; or why it is not allowed.
    /// </summary>
    public static string ForAttack(Unit target, AbilityPreview preview, string onHit = "", AbilityDefinition? ability = null)
    {
        var header = $"{target.Definition.Name} · {ForThermal(target.Thermal.Value)}";
        if (!preview.IsValid)
        {
            return $"{header}\n{ForReason(preview.Reason)}";
        }

        var hit = preview.HitChance >= 1 ? "No roll"
            : $"Hit {Math.Round(preview.HitChance * 100)}% · Graze {Math.Round(preview.GrazeChance * 100)}%";
        var damage = preview.MaxDamage > 0 ? $" · {preview.MinDamage}–{preview.MaxDamage} dmg" : "";
        var tokens = ability is null ? "" : $"{ForTokens(ability.Tokens)} + ";
        var cost = preview.Cost is { } plan ? $"\nCost: {tokens}{ForCost(plan)}" : "";
        var conditions = ability?.Spell is { } spell ? ForConditionsGiven(spell, rolled: preview.HitChance < 1) : "";
        var extra = onHit.Length > 0 ? $"\n{onHit}" : "";
        return $"{header}\n{hit}{damage}{(conditions.Length > 0 ? $"\n{conditions}" : "")}{cost}{extra}";
    }

    /// <summary>Action tokens as pips, e.g. <c>◆◆</c> (Rulebook §5.2).</summary>
    public static string ForTokens(int tokens) => new('◆', Math.Max(tokens, 0));

    /// <summary>
    /// The conditions a spell gives its target (Rulebook §7): <c>On a Hit: Pinned (a Graze gives none)</c> when rolled,
    /// <c>Gives Stoneskin</c> otherwise; empty when it gives none.
    /// </summary>
    public static string ForConditionsGiven(SpellDefinition spell, bool rolled)
    {
        ArgumentNullException.ThrowIfNull(spell);
        var names = spell.Effects.OfType<ApplyConditionEffect>().Select(c => ConditionName(c.ConditionId)).Distinct().ToList();
        if (names.Count == 0)
        {
            return "";
        }

        var list = string.Join(", ", names);
        return rolled ? $"On a Hit: {list} (a Graze gives none)" : $"Gives {list}";
    }

    /// <summary>
    /// A cell-targeted spell without an area on the hovered cell (walls, Condense, Draw Water, Boil, Quicklime): its name,
    /// the cells it would fill and the cost; or why it can't be cast there.
    /// </summary>
    public static string ForCell(AbilityDefinition ability, ValidationReason reason, CostPlan? cost, int cells)
    {
        ArgumentNullException.ThrowIfNull(ability);
        if (reason != ValidationReason.None)
        {
            return $"{ability.Name}\n{ForReason(reason)}";
        }

        var where = cells > 1 ? $" · {cells} cells" : "";
        var paid = cost is { } plan ? $"\nCost: {ForTokens(ability.Tokens)} + {ForCost(plan)}" : "";
        return $"{ability.Name}{where}{paid}";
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
            WeaponDefinition w => (w.TwoHanded ? "Two-handed\n" : "") + string.Join("\n", w.Abilities.Select(a => ForAbility(a))),
            AmmunitionDefinition a => $"{a.AmmoType}" + (a.BonusDamage is { } bonus ? $" · +{bonus} damage" : "")
                + (a.OnHit.Count > 0 ? $" · on hit: {string.Join(", ", a.OnHit.Select(OnHitText))}"
                    : a.BonusDamage is null ? " · no extra effect" : ""),
            ConsumableDefinition c => string.Join(", ", c.Effects.Select(ConsumableEffectText)) + UseCostText(c.Cost),
            ReagentDefinition => "Spent by Chemistry spells",
            GearDefinition g => ForGear(g.Bonuses),
            _ => "",
        };
        var description = item.Description.Length > 0 ? $"\n{item.Description}" : "";
        return $"{item.Name}{count} ({item.Category})\n{fits}\n{details}{description}";
    }

    /// <summary>
    /// What worn gear does while equipped (Rulebook §8.8, §8.9), e.g. <c>+6 Defense · −1 Stride</c>; <c>No effect</c> when
    /// it changes nothing.
    /// </summary>
    public static string ForGear(GearBonuses bonuses)
    {
        ArgumentNullException.ThrowIfNull(bonuses);
        var parts = new List<string>();
        if (bonuses.Defense != 0)
        {
            parts.Add($"{Signed(bonuses.Defense)} Defense");
        }

        if (bonuses.Stride != 0)
        {
            parts.Add($"{Signed(bonuses.Stride)} Stride");
        }

        if (bonuses.KineticPerStride != 0)
        {
            parts.Add($"{Signed(bonuses.KineticPerStride)} Kinetic from each Stride action that ends 2+ cells away");
        }

        if (bonuses.ThermalLimit != 0)
        {
            parts.Add($"{Signed(bonuses.ThermalLimit)} Thermal limit");
        }

        if (bonuses.JumpRange != 0)
        {
            parts.Add($"lightning jumps {Signed(bonuses.JumpRange)} cell farther");
        }

        if (bonuses.StoneDiscount != 0)
        {
            parts.Add($"stone costs −{bonuses.StoneDiscount} (at least 1)");
        }

        return parts.Count == 0 ? "No effect" : "While worn: " + string.Join(" · ", parts);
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

    /// <summary>
    /// What a spell cost would take now, Mana first (the cost line's order), e.g. <c>2 Mana</c>, <c>1 Mana + 4 Kinetic</c>;
    /// or why it can't be paid.
    /// </summary>
    public static string ForCost(CostPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var water = plan.WaterCells.Count > 0 ? [$"{plan.WaterCells.Count} water"] : Array.Empty<string>();
        water = plan.StoneCells.Count > 0 ? [.. water, $"{plan.StoneCells.Count} stone"] : water;
        water = plan.SpentCondition is not null ? [.. water, "1 Charged"] : water;
        water = plan.RubbleCells.Count > 0 ? [.. water, $"{plan.RubbleCells.Count} rubble"] : water;
        water = [.. water, .. plan.ReagentItems.Select(r => $"{r.Count} {ReagentName(r.ItemId)}")];
        var hp = plan.CastsWithHp ? [$"{plan.Hp} HP (not enough Mana: +1 Corruption)"] : Array.Empty<string>();
        return plan.IsAffordable
            ? string.Join(" + ", hp.Concat(water).Concat(
                plan.Changes.OrderBy(c => c.Pool == PoolKind.Mana ? 0 : 1).Select(ForPoolChange)))
            : ForReason(plan.Reason);
    }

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

    /// <summary>
    /// Spell description for the action bar tooltip, below the cost line (which has the name, turn resource, mana and
    /// kinetic): school and delivery, range, roll, effects, requirements, consequence, text.
    /// </summary>
    public static string ForSpell(AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        var spell = ability.Spell ?? throw new ArgumentException($"'{ability.Id}' is not a spell.", nameof(ability));
        var range = ability.MinRange == ability.MaxRange ? $"{ability.MaxRange}" : $"{ability.MinRange}–{ability.MaxRange}";
        var effects = string.Join(", ", spell.Effects.Select(e => e switch
        {
            DamageEffect { BoostCondition: { } boost, BoostedDamage: { } boosted } d =>
                $"{d.Damage} damage ({boosted} against a {ConditionName(boost)} target)",
            DamageEffect { ObjectMultiplier: > 1 } d => $"{d.Damage} damage (objects: ×{d.ObjectMultiplier})",
            DamageEffect d => $"{d.Damage} damage",
            QuicklimeEffect q => $"against a Wet target also {q.FireDamage} Fire and +{q.Heat} heat, drying its cell; "
                + "aimed at a wet cell, dries it",
            OilEffect => "the cells become oiled (oil on a fire catches at once)",
            SmokeEffect => "smoke fills the area",
            RefineEffect r => $"the rubble becomes plain ground; gain {r.Count} random Reagents (1d{r.Table.Count}: "
                + $"{string.Join(", ", r.Table.Select((t, i) => $"{i + 1} {t.Name}"))})",
            NeutralizeEffect n => $"prevent {string.Join(" or ", n.Conditions.Select(ConditionName))}; damage still applies",
            PullEffect p => $"pull up to {p.Cells} toward you, stopping beside you (Graze {p.GrazeCells}; collision "
                + $"{p.CollisionDamage} + Might)",
            GravityWellEffect g => $"each unit slides up to {g.Cells} toward the center, farthest first (Graze "
                + $"{g.GrazeCells}); each one moved takes {g.Damage} + Might (no collision damage)",
            ShiftMassEffect s => $"the first target becomes {ConditionName(s.FirstCondition)}, the second "
                + ConditionName(s.SecondCondition),
            DropEffect d => $"automatic Hit: it falls for {d.Damage} + Might ({d.HeavyDamage} + Might if "
                + $"{ConditionName(d.HeavyCondition)}); each enemy within {d.Radius} of the landing is rolled against "
                + $"for {d.Shockwave}",
            AnchorEffect => "the movement doesn't happen",
            ThermalEffect t => t.TargetDelta > 0 ? $"target +{t.TargetDelta} heat" : $"target {t.TargetDelta} heat",
            PushEffect p => $"push {p.Cells} (collision {p.CollisionDamage} + Might; Graze: half, you slide back "
                + $"{p.GrazeRecoil})",
            WallEffect { MeltThermal: null } w => w.OneCell
                ? $"raise a permanent {w.Name} on the empty cell ({w.MaxHp} HP; rubble when destroyed)"
                : $"raise a permanent {w.Name} on up to 3 cells in front of you ({w.MaxHp} HP; rubble when destroyed)",
            WallEffect w => $"raise a {w.Name} on up to 3 cells in front of you ({w.MaxHp} HP, thermal "
                + $"{w.StartThermal}, warms {Signed(w.ThermalPerRound)} per round, melts at {w.MeltThermal})",
            GroundSlideEffect g => $"carry the target up to {g.Cells} cells in a straight line to a cell you pick, "
                + "smoothing the rubble on the way (no Kinetic, no Opportunity Attacks; Pinned doesn't stop it)",
            LoseReactionEffect => "on a Hit, it loses its reaction until its next turn",
            FractureEffect f => $"the object takes {f.ObjectDamage} + Might; each unit within {f.Radius} of it is rolled "
                + $"against for {f.BurstDamage} + Might",
            BulwarkEffect b => $"+{b.DefenseBonus} Defense against it (a natural 20 still crits)",
            CryoShellEffect c => $"+{c.DefenseBonus} Defense against the blow, recalculated (a natural 20 still crits)",
            SurgeEffect h => $"+{h.MovePoints} movement points to each Stride this turn (no Kinetic from them)",
            MomentumStrikeEffect m => $"melee weapon hit + {m.BonusDie} per {m.KineticPerDie} Kinetic spent "
                + "(no Kinetic from the hit)",
            ApplyConditionEffect c => $"target becomes {ConditionName(c.ConditionId)}",
            AccelerateEffect a => $"+{a.AttackBonus} to hit and +{a.BonusDamage} damage",
            DeflectEffect d => $"+{d.DefenseBonus} Defense against the projectile, recalculated (a natural-20 "
                + "Critical becomes a Hit)",
            AbsorbEffect a => $"reduce the damage by {a.Reduction}; gain the Kinetic absorbed",
            ThermalTransferEffect t => $"move up to {t.MaxAmount} of your heat or cold into the target",
            CryoSnapEffect c => $"the attacker {Signed(c.AttackerDelta)} heat",
            RemoveConditionEffect r => $"ends {ConditionName(r.ConditionId)}",
            HealingEffect h => $"heal {h.Amount} + Might",
            RepelEffect r => $"the attacker slides {r.Cells} away and its attack is lost; a Charged attacker takes "
                + $"{r.Damage} + Might",
            BoilEffect => "the wet cell boils into steam",
            FreezeEffect => "wet cells become ice; units on them are rolled against",
            SlideEffect s => $"slides {s.Cells} away from you (collision {s.CollisionDamage}"
                + $"{(s.AddsMight ? " + Might" : "")})",
            ClearSteamEffect => "blows the steam and smoke away",
            CondenseEffect c => $"the dry cell and up to {c.MaxCells} dry cells you pick beside it become wet",
            DrawWaterEffect => "the water lands on the dry cell (a second on a dry cell you pick beside it)",
            QuenchEffect => "cancel the heat; the unit becomes Wet and the water lands under it",
            ChosenBoilEffect b => $"ignites the oil; up to {b.MaxCells} wet cells you pick boil",
            FlareEffect f => $"lights the darkness within {f.Radius} of the target and ends Veiled in the area",
            DarknessEffect => "darkness fills the area",
            EclipseEffect c => $"ends {string.Join(" and ", c.Conditions.Select(ConditionName))} and puts out fires "
                + $"in the area; if it absorbed any, you become {ConditionName(c.CasterCondition)}",
            MirageEffect => "the attack drops one tier",
            _ => e.GetType().Name,
        }));
        var description = ability.Description.Length > 0 ? $"\n{ability.Description}" : "";
        var consequence = spell.CasterThermal != 0 ? $"\n{ForConsequence(spell)}"
            : spell.CasterCondition is { } gained ? $"\nAfterwards: you become {ConditionName(gained)}"
            : "";
        consequence += spell.SpendsTargetCondition && spell.TargetCondition is { } spent
            ? $"\nSpends the target's {ConditionName(spent)}"
            : spell.Cost is ChargedAndManaCost charge
                ? $"\nSpends one {ConditionName(charge.ConditionId)}: yours or a unit's within {charge.Reach}"
            : spell.Cost is ReagentAndManaCost reagents
                ? $"\nSpends {string.Join(" + ", reagents.Reagents.Select(r => $"{r.Count} {ReagentName(r.ItemId)}"))} "
                    + "from your bag"
            : spell.Cost is RubbleAndManaCost rubble ? $"\nHarvests {rubble.Rubble} rubble within 1 of you"
                : "";
        var kind = ability.Delivery == Delivery.Melee ? "melee" : "ranged";
        var ammo = ability.Ammunition is { } type
            ? $"\nSpends one {type.ToString().ToLowerInvariant()} (hit or miss)"
            : "";
        var allKinetic = spell.Cost is AllKineticAndManaCost all
            ? $"\nSpends all your Kinetic (at least {all.Minimum})"
            : "";
        var requirement = spell.TargetCondition is { } needed
            ? spell.SecondTarget
                ? $"\nTwo targets, both {ConditionName(needed)}, in sight of each other"
                : $"\nOnly against a target that is {ConditionName(needed)}"
            : spell.PairRange > 0 ? $"\nTwo targets within {spell.PairRange} of each other"
            : "";
        var lightning = spell.Conductor is { } conductor
            ? $"\nLightning: ends {ConditionName(conductor)} on every unit it hits"
                + (spell.JumpRange > 0
                    ? $"; on a Hit, jumps up to {spell.MaxJumps} times to a {ConditionName(conductor)} or Wet enemy "
                        + $"within {spell.JumpRange} of the last one hit ({spell.JumpDamage} + Might, a roll each; "
                        + "a Graze or Miss stops it)"
                    : "")
            : "";
        var roll = ability.IsReaction ? $"Reaction ({ForTrigger(spell)})"
            : spell.Area is { } noRoll && ability.Attack == AttackAttribute.None ? $"{ForArea(noRoll)} · no roll"
            : spell.Area is { } area ? $"{ForArea(area)} · d20 vs Defense per unit"
            : ability.Attack == AttackAttribute.None ? "no roll"
            : spell.SecondTarget && spell.Conductor is not null ? "the line between them · d20 vs Defense per unit"
            : spell.SecondTarget ? "d20 vs Defense per enemy target"
            : "d20 vs Defense against enemies";
        return $"{spell.School} · {kind}\nRange {range} · {roll}\n{effects}" +
            $"{allKinetic}{ammo}{requirement}{lightning}{consequence}{description}";
    }

    /// <summary>
    /// What an area cast would reach (Rulebook §4.7, §2.4), from <see cref="BattleEngine.PreviewArea"/>: one line per unit
    /// with its Hit and Graze chances (allies marked; objects and willing allies: no roll), the damage range and the
    /// caster's thermal afterwards (the consequence once per unit), e.g.
    /// <c>Flashpoint reaches 2:\nAsh-Kin Marauder: Hit 55% · Graze 20%\nVanguard (ally!): Hit 60% · Graze 20%\n5–14 dmg
    /// (Graze: half)\nYour thermal +4 → 0</c>.
    /// </summary>
    public static string ForArea(Unit caster, AbilityDefinition spell, AreaPreview preview, IReadOnlyBattleState state)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(spell);
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(state);
        var data = spell.Spell ?? throw new ArgumentException($"'{spell.Id}' is not a spell.", nameof(spell));
        var paid = data.Cost is ThermalAndManaCost cost ? -cost.Thermal : 0;
        var consequence = data.CasterThermal * preview.Units.Count;
        var after = caster.Thermal.Value + paid + consequence;
        var thermal = paid == 0 && consequence == 0 ? ""
            : $"\nYour thermal {Signed(caster.Thermal.Value)} → {Signed(after)}"
                + (caster.Thermal.Add(paid).CanAdd(consequence) ? "" : " (overload!)");
        if (preview.Units.Count == 0)
        {
            return $"{spell.Name} reaches nobody here{thermal}";
        }

        var lines = preview.Units.Select(p =>
        {
            var unit = state.GetUnit(p.Unit);
            var who = unit.IsObject ? $"{unit.Definition.Name} (object)"
                : unit.Id == caster.Id ? $"{unit.Definition.Name} (you!)"
                : unit.Faction == caster.Faction ? $"{unit.Definition.Name} (ally!)"
                : unit.Definition.Name;
            var odds = p.Rolled
                ? $"Hit {Math.Round(p.HitChance * 100)}% · Graze {Math.Round(p.GrazeChance * 100)}%"
                : "no roll";
            return $"{who}: {odds}";
        });
        var damage = preview.MaxDamage > 0
            ? $"\n{preview.MinDamage}–{preview.MaxDamage} dmg{(preview.Units.Any(u => u.Rolled) ? " (Graze: half)" : "")}"
            : "";
        var conditions = ForConditionsGiven(data, rolled: preview.Units.Any(u => u.Rolled));
        return $"{spell.Name} reaches {preview.Units.Count}:\n{string.Join("\n", lines)}{damage}"
            + $"{(conditions.Length > 0 ? $"\n{conditions}" : "")}{thermal}";
    }

    /// <summary>
    /// The pick step of Flashpoint (Rulebook §12.3), Condense and Draw Water (§13), e.g.
    /// <c>Picked 1 of up to 2 cells — click a highlighted cell, or the target to cast</c>.
    /// </summary>
    public static string ForPicking(int picked, int max) =>
        $"Picked {picked} of up to {max} cells — click a highlighted cell, or the target to cast";

    /// <summary>
    /// The stone pick of a Matter spell (Rulebook §16), e.g. <c>Stone: picked 1 of 2 — click plain ground beside you, or
    /// the target to cast (the rest as outlined)</c>.
    /// </summary>
    public static string ForStonePicking(int picked, int max) =>
        $"Stone: picked {picked} of {max} — click plain ground beside you, or the target to cast (the rest as outlined)";

    /// <summary>The rubble pick of Refine (Rulebook §17), like the stone pick.</summary>
    public static string ForRubblePicking(int picked, int max) =>
        $"Rubble: picked {picked} of {max} — click rubble beside you, or yourself to cast (the rest as outlined)";

    /// <summary>A Reagent's display name by item id (<c>vitriol</c> → <c>Vitriol</c>).</summary>
    public static string ReagentName(string itemId) =>
        itemId.Length == 0 ? itemId : char.ToUpperInvariant(itemId[0]) + itemId[1..];

    /// <summary>
    /// The Charged pick of a Light spell (Rulebook §15): <c>Charged: click the unit that pays, or the target to cast
    /// (the nearest yours first)</c>.
    /// </summary>
    public static string ForChargePicking() =>
        "Charged: click the unit that pays, or the target to cast (yours first, then an ally's, then an enemy's)";

    /// <summary>
    /// Arc Discharge's jumps on a hit, if each jump hits (Rulebook §14), e.g. <c>Then may jump to: Ash-Kin Marauder, Crag Hound</c>.
    /// </summary>
    public static string ForChain(Unit caster, IReadOnlyList<(UnitId From, UnitId To)> jumps, IReadOnlyBattleState state)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(jumps);
        ArgumentNullException.ThrowIfNull(state);
        var names = jumps.Select(j => state.GetUnit(j.To).Definition.Name);
        return $"Then may jump to: {string.Join(", ", names)}";
    }

    /// <summary>Why a thermal cost can't be paid: <c>Too cold (needs thermal ≥ +4)</c> / <c>Too warm (needs thermal ≤ −4)</c>.</summary>
    public static string ForThermalShortfall(ThermalAndManaCost cost)
    {
        ArgumentNullException.ThrowIfNull(cost);
        return cost.Thermal > 0
            ? $"{ForReason(ValidationReason.TooCold)} (needs thermal ≥ +{cost.Thermal})"
            : $"{ForReason(ValidationReason.TooWarm)} (needs thermal ≤ {cost.Thermal})";
    }

    /// <summary>Why a water cost can't be paid: <c>Not enough water nearby (needs 2 within 3)</c> (Rulebook §4.9).</summary>
    public static string ForWaterShortfall(WaterAndManaCost cost, int reach)
    {
        ArgumentNullException.ThrowIfNull(cost);
        var needed = cost.UpTo ? 1 : cost.Water;
        return $"{ForReason(ValidationReason.NotEnoughWater)} (needs {needed} within {reach})";
    }

    /// <summary>A condition's display name by id (<c>overheated</c> → <c>Overheated</c>); the id itself if unknown.</summary>
    public static string ConditionName(string conditionId) =>
        Crpg.Core.Conditions.ConditionCatalog.Default.All.FirstOrDefault(c => c.Id == conditionId)?.Name ?? conditionId;

    /// <summary>An area's shape: <c>radius 1 around the cell</c>, <c>cone 3 long</c>.</summary>
    public static string ForArea(SpellArea area) => area switch
    {
        RadiusArea r => $"radius {r.Radius} around the cell",
        ConeArea c => $"cone of radius {c.Radius} toward the cell",
        LineArea l => $"line of {l.Length} toward the cell",
        _ => "area",
    };

    /// <summary>When a reaction spell is offered, e.g. <c>when a projectile hits you or an adjacent ally</c>.</summary>
    public static string ForTrigger(SpellDefinition spell)
    {
        ArgumentNullException.ThrowIfNull(spell);
        return spell.Effects.OfType<ReactionEffect>().FirstOrDefault() switch
        {
            AccelerateEffect => "before you or an ally in range shoots or throws",
            DeflectEffect => "when a physical projectile would Hit, Graze or Crit you or an adjacent ally",
            AbsorbEffect => "when you are about to take melee or collision damage",
            CryoSnapEffect => "when an enemy would Hit, Graze or Crit you in melee",
            CryoShellEffect => "when an enemy's melee attack would Hit, Graze or Crit you",
            RepelEffect => "while Charged, before an enemy attacks you in melee",
            QuenchEffect => "when a spell is about to heat you or an ally in range",
            BulwarkEffect => "before an enemy's ranged attack or spell at you or an adjacent ally",
            AnchorEffect => "when another unit is about to shove, pull or slide you or an adjacent ally",
            MirageEffect => "when an attack would Hit, Graze or Crit you",
            NeutralizeEffect => "when acid or poison is about to give you or an ally in range a condition",
            _ => "never",
        };
    }

    /// <summary>The weapon in hand, with the ammunition when it shoots, e.g. <c>Recurve Bow · Arrow ×20</c>.</summary>
    public static string ForWeapon(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (unit.EquippedWeapon is not { } weapon)
        {
            return "unarmed";
        }

        return weapon.Abilities.Any(a => a.Ammunition is not null) ? $"{weapon.Name} · {ForAmmunition(unit)}" : weapon.Name;
    }

    /// <summary>
    /// Ability summary, e.g. <c>Hurl: ranged 1–6, 1d6 + Might (thrown, weapon lost)</c>; without the name (under a cost
    /// line, which already has it) <c>Ranged 1–6, 1d6 + Might (thrown, weapon lost)</c>. Spells: <see cref="ForSpell"/>.
    /// </summary>
    public static string ForAbility(AbilityDefinition ability, bool withName = true)
    {
        ArgumentNullException.ThrowIfNull(ability);
        if (ability.IsSpell)
        {
            return withName ? $"{ability.Name}\n{ForSpell(ability)}" : ForSpell(ability);
        }

        if (ability.IsAid)
        {
            return withName ? $"{ability.Name}\n{ability.Description}" : ability.Description; // Rulebook §3.3
        }

        var kind = ability.Delivery == Delivery.Melee ? "melee" : "ranged";
        var range = ability.MinRange == ability.MaxRange ? $"{ability.MaxRange}" : $"{ability.MinRange}–{ability.MaxRange}";
        var thrown = ability.ConsumesWeapon ? " (thrown, weapon lost)"
            : ability.Ammunition is { } ammo ? $" (spends one {ammo.ToString().ToLowerInvariant()})"
            : "";
        var summary = $"{kind} {range}, {ability.Damage} + Might{thrown}";
        return withName ? $"{ability.Name}: {summary}" : char.ToUpperInvariant(summary[0]) + summary[1..];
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
        ValidationReason.NoTokensLeft => "Not enough action tokens",
        ValidationReason.Unreachable => "Out of reach",
        ValidationReason.UnknownAbility => "Unknown ability",
        ValidationReason.OutOfRange => "Out of range",
        ValidationReason.InvalidTarget => "Not a valid target",
        ValidationReason.NoLineOfSight => "No direct line of sight",
        ValidationReason.ItemNotCarried => "Not in the bag",
        ValidationReason.AlreadyEquipped => "Already equipped",
        ValidationReason.WrongSlot => "Doesn't fit that slot",
        ValidationReason.HandBlocked => "Blocked by a two-handed weapon",
        ValidationReason.SlotEmpty => "Nothing equipped there",
        ValidationReason.NoAmmunition => "No ammunition",
        ValidationReason.NotEnoughResources => "Not enough resources",
        ValidationReason.NotEnoughWater => "Not enough water nearby",
        ValidationReason.NotEnoughStone => "Not enough plain ground beside you",
        ValidationReason.InvalidDestination => "Pick a cell 1–3 away in a straight line, with nothing in the way",
        ValidationReason.Blinded => "Blind: no ranged attacks",
        ValidationReason.NoChargeToSpend => "No Charged unit within 2 (you included) to spend",
        ValidationReason.TargetVeiled => "Veiled: only targetable from an adjacent cell",
        ValidationReason.TargetInDarkness => "In darkness: can't be targeted at range from outside it",
        ValidationReason.TooWarm => "Too warm",
        ValidationReason.NotUsable => "Can't be used",
        ValidationReason.NoEffect => "It would do nothing now",
        ValidationReason.ReactionPending => "Waiting for a reaction",
        ValidationReason.NoReactionPending => "No reaction to answer",
        ValidationReason.NotYourReaction => "Not this unit's reaction",
        ValidationReason.ReactionOnly => "Reaction: used when its trigger happens",
        ValidationReason.NoMeleeAttack => "Needs a melee weapon",
        ValidationReason.TooCold => "Too cold",
        ValidationReason.TargetLacksCondition => "The target isn't in the needed state",
        ValidationReason.NoThermalToMove => "No heat or cold to move",
        ValidationReason.SecondTargetMissing => "Pick the second target",
        ValidationReason.TargetsOutOfSight => "The targets can't see each other",
        ValidationReason.TargetsTooFar => "The targets are too far apart",
        ValidationReason.Levitated => "No melee attacks by or at a Levitated unit",
        ValidationReason.InvalidChosenCell => "Pick one of the highlighted cells",
        ValidationReason.InvalidReactionChoice => "One reaction per hero, each spell once",
        ValidationReason.NotInCombat => "Only in combat",
        ValidationReason.InCombat => "Not during combat",
        ValidationReason.NotInParty => "Not a party member",
        ValidationReason.NotEnoughReagents => "Missing Reagents in your bag",
        ValidationReason.NotEnoughRubble => "Not enough rubble beside you",
        ValidationReason.NoSuchDrop => "Already taken",
        ValidationReason.NotAVendor => "Not a vendor",
        ValidationReason.NotForSale => "Not for sale here",
        ValidationReason.SoldOut => "Sold out",
        ValidationReason.NotEnoughGold => "Not enough gold",
        ValidationReason.InvalidRecipient => "Pick another hero",
        ValidationReason.InvalidAmount => "Not that many",
        ValidationReason.AlreadyStabilized => "Already stabilized",
        ValidationReason.NoSalve => "No Vitality Salve in your bag",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown validation reason."),
    };

    /// <summary>
    /// A paid pool change in Rulebook terms (§9.2), e.g. <c>4 Kinetic</c>, <c>2 Mana</c>, <c>2 heat</c> (thermal down),
    /// <c>2 cold</c> (thermal up).
    /// </summary>
    public static string ForPoolChange(PoolChange change) => change.Pool switch
    {
        PoolKind.Mana => $"{-change.Delta} Mana",
        PoolKind.Kinetic => $"{-change.Delta} Kinetic",
        PoolKind.Thermal => change.Delta < 0 ? $"{-change.Delta} heat" : $"{change.Delta} cold",
        _ => change.ToString(),
    };


    private static string ConsumableEffectText(ConsumableEffect effect) => effect switch
    {
        RestoreManaEffect m => $"+{m.Mana} mana (up to your max)",
        HealEffect h => $"heals {h.Amount} HP (up to your max)",
        RouseEffect => "gets an Unconscious ally up with 1 HP (outside combat; click the ally)",
        GainKineticEffect k => $"+{k.Amount} Kinetic (a gain: at the maximum you become Charged; in combat)",
        TemperEffect t => $"Thermal moves up to {t.Amount} toward 0 (in combat)",
        GainConditionEffect c => $"you gain {ConditionName(c.ConditionId)} (in combat)",
        _ => effect.GetType().Name,
    };

    /// <summary>The use cost of a consumable in combat, e.g. <c> · costs ◆</c>; <c> · free</c> when it costs nothing.</summary>
    private static string UseCostText(ItemUseCost cost) =>
        cost.Tokens == 0 ? " · free" : $" · costs {new string('◆', cost.Tokens)}";

    private static string Signed(int value) => value < 0 ? $"{value}" : $"+{value}";
}
