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
    /// click to talk", an object (a Stone Wall) its HP. The full information is the unit sheet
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
            "10 + armor + shield + natural armor, then Hardened, Corroded and reactions.";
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
        "Resilience" => $"Resilience {value}.\nMaximum HP is base + 3 × Resilience. Maximum Heat is 7 + Resilience.",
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

    /// <summary>The Heat pool, e.g. <c>Heat 3/9: fire spells spend it, cold spells gain it</c> (Rulebook §9.5).</summary>
    public static string ForHeat(ResourcePool heat) =>
        $"Heat {heat.Value}/{heat.Max}\nFire spells spend it; cold spells, Frost Tip and Cryo Snap gain it. It never decays and "
        + "resets to 0 after combat.";

    /// <summary>
    /// The temperature marks <paramref name="unit"/> holds (Rulebook §9.6), e.g. <c>Scorched, Wet</c>: Scorched, Chilled,
    /// Overheated, Frostbite and Wet; empty when none.
    /// </summary>
    public static string ForTemperature(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        var c = Crpg.Core.Conditions.ConditionCatalog.Default;
        string[] ids = [c.Scorched.Id, c.Chilled.Id, c.Overheated.Id, c.Frostbite.Id, c.Wet.Id];
        return string.Join(", ", ids.Where(unit.HasCondition).Select(ConditionName));
    }

    /// <summary>
    /// What a heating effect would do to <paramref name="unit"/> now (Rulebook §9.6), e.g. <c>Scorched</c>,
    /// <c>ends Chilled</c>, <c>overload: 1d4 Fire, Overheated</c>.
    /// </summary>
    public static string ForHeating(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        var c = Crpg.Core.Conditions.ConditionCatalog.Default;
        return unit.IsObject ? "nothing (objects have no temperature)"
            : unit.HasCondition(c.Scorched.Id)
                ? $"overload: {RulesConfig.Default.Magic.OverloadDamage} Fire, {c.Overheated.Name}"
            : unit.HasCondition(c.Chilled.Id) ? $"ends {c.Chilled.Name}"
            : c.Scorched.Name;
    }

    /// <summary>
    /// What a chilling effect would do to <paramref name="unit"/> now (Rulebook §9.6; twice on a Wet unit), e.g.
    /// <c>Chilled</c>, <c>ends Scorched</c>, <c>overload: 1d4 Ice, Frostbite</c>.
    /// </summary>
    public static string ForChilling(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        var c = Crpg.Core.Conditions.ConditionCatalog.Default;
        var scorched = unit.HasCondition(c.Scorched.Id);
        var wet = unit.HasCondition(c.Wet.Id);
        return unit.IsObject ? "nothing (objects have no temperature)"
            : unit.HasCondition(c.Chilled.Id) || (wet && !scorched)
                ? $"overload: {RulesConfig.Default.Magic.OverloadDamage} Ice, {c.Frostbite.Name}"
            : scorched ? (wet ? $"ends {c.Scorched.Name}, then {c.Chilled.Name}" : $"ends {c.Scorched.Name}")
            : c.Chilled.Name;
    }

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
            GroundState.Water => "wet: makes units Wet; heat boils it into steam",
            GroundState.Ice => "not wet; thaws to water (heat: at once)",
            GroundState.Oil => "walking onto it ends that Stride; heat ignites it",
            GroundState.Burning => "entering or starting a turn here: 1d4 Fire and apply Scorched; lights within 1",
            _ => "",
        }));
        var effects = state.AreaEffects.At(cell).Select(a => Line(ForAreaEffect(a), state.AreaEffects.RoundsLeft(cell, a), a switch
        {
            AreaEffect.Steam => "blocks ranged lines through it; Blind inside",
            AreaEffect.ToxicCloud => "entering or starting a turn inside: Poisoned (no roll); doesn't block sight",
            AreaEffect.Darkness => "units outside can't target units inside at range",
            AreaEffect.Electrified => "entering or starting a turn here: Electric damage and Charged, once per Electrify",
            AreaEffect.BallLightning => "an orb: strikes the nearest Charged or Wet enemy within 3 at the round's end",
            AreaEffect.Lighten => "every unit inside is Buoyant while it stays",
            AreaEffect.Press => "entering costs double movement; no Buoyant or Levitated inside",
            AreaEffect.GravityWell => "at each round end, every unit inside slides 1 cell toward the centre",
            AreaEffect.Cyclone => "entering or ending a turn inside: apply Chilled (no roll); entering costs double movement; at each round end, every unit inside is pulled 1 cell toward the centre",
            AreaEffect.HeatWave => "entering or ending a turn inside: apply Scorched (no roll); ice thaws, water boils into steam",
            AreaEffect.Tempest => "entering or ending a turn inside: Wet and Charged (no roll)",
            AreaEffect.Hush => "silence: units inside can't cast spells, Reaction spells included",
            AreaEffect.Slipstream => Tailwind.Side(state, cell) is Faction.Enemy
                ? "the enemies' tailwind: their moves provoke no Opportunity Attacks, Stride +2; yours −2"
                : "your tailwind: your units' moves provoke no Opportunity Attacks, Stride +2; enemies −2",
            _ => "",
        } + Centre(a)));
        return string.Join("\n", ground.Concat(effects));

        string Centre(AreaEffect zone) => WeatherCentre.Of(state, cell, zone) is { } centre
            ? $" — centre ({centre.X}, {centre.Y}): only Wind over the centre blows it away"
            : "";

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
    /// given), the target's temperature marks and what a heating or chilling effect would do to it; or why it is not
    /// allowed.
    /// </summary>
    public static string ForAttack(Unit target, AbilityPreview preview, string onHit = "", AbilityDefinition? ability = null)
    {
        var marks = ForTemperature(target);
        var header = marks.Length > 0 ? $"{target.Definition.Name} · {marks}" : target.Definition.Name;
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
        var temperature = ability?.Spell is { } given ? ForTemperatureGiven(given, target, preview.HitChance < 1) : "";
        conditions = string.Join("\n", new[] { conditions, temperature }.Where(t => t.Length > 0));
        var extra = onHit.Length > 0 ? $"\n{onHit}" : "";
        return $"{header}\n{hit}{damage}{(conditions.Length > 0 ? $"\n{conditions}" : "")}{cost}{extra}";
    }

    /// <summary>Action tokens as pips, e.g. <c>◆◆</c> (Rulebook §5.2).</summary>
    public static string ForTokens(int tokens) => new('◆', Math.Max(tokens, 0));

    /// <summary>
    /// The conditions a spell gives its target (Rulebook §7): <c>On a Hit: Pinned (a Graze gives none)</c> when rolled,
    /// <c>Gives Hardened</c> otherwise; empty when it gives none.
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
    /// The heating or chilling effect a spell gives <paramref name="target"/>, e.g. <c>On a Hit: heating → overload: 1d4
    /// Fire, Overheated</c> (a Graze gives none, Rulebook §9.6); empty when it has neither.
    /// </summary>
    public static string ForTemperatureGiven(SpellDefinition spell, Unit target, bool rolled)
    {
        ArgumentNullException.ThrowIfNull(spell);
        var parts = new List<string>();
        if (spell.Effects.Any(e => e is HeatingEffect))
        {
            parts.Add($"heating → {ForHeating(target)}");
        }

        if (spell.Effects.Any(e => e is ChillingEffect))
        {
            parts.Add($"chilling → {ForChilling(target)}");
        }

        return parts.Count == 0 ? "" : rolled ? $"On a Hit: {string.Join(", ", parts)}" : string.Join(", ", parts);
    }

    /// <summary>
    /// A cell-targeted spell without an area on the hovered cell (Quicklime, Ball Lightning): its name and the cost; or
    /// why it can't be cast there.
    /// </summary>
    public static string ForCell(AbilityDefinition ability, ValidationReason reason, CostPlan? cost)
    {
        ArgumentNullException.ThrowIfNull(ability);
        if (reason != ValidationReason.None)
        {
            return $"{ability.Name}\n{ForReason(reason)}";
        }

        var paid = cost is { } plan ? $"\nCost: {ForTokens(ability.Tokens)} + {ForCost(plan)}" : "";
        return $"{ability.Name}{paid}";
    }

    /// <summary>
    /// What the loaded ammunition adds on a hit against <paramref name="target"/>, e.g. <c>On a Hit: heating → Scorched</c>;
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
            HeatingEffect => $"heating → {ForHeating(target)}",
            _ => e.GetType().Name,
        });
        return $"On a Hit: {string.Join(", ", parts)} (nothing on a Graze)";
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

        if (bonuses.HeatMax != 0)
        {
            parts.Add($"{Signed(bonuses.HeatMax)} maximum Heat (with the Heat pool)");
        }

        if (bonuses.ComponentMax != 0)
        {
            parts.Add($"{Signed(bonuses.ComponentMax)} maximum to one component, chosen when equipped (with the components)");
        }

        if (bonuses.JumpRange != 0)
        {
            parts.Add($"lightning jumps {Signed(bonuses.JumpRange)} cell farther");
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
        HeatingEffect => "apply Scorched on a Hit",
        _ => effect.GetType().Name,
    };

    /// <summary>
    /// What a spell cost would take now, Mana first (the cost line's order), e.g. <c>2 Mana</c>, <c>1 Mana + 4 Kinetic</c>;
    /// or why it can't be paid.
    /// </summary>
    public static string ForCost(CostPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var water = plan.SpentConditions.Count > 0 ? [$"{plan.SpentConditions.Count} Charged"] : Array.Empty<string>();
        var hp = plan.CastsWithHp ? [$"{plan.Hp} HP (not enough Mana: +1 Corruption)"] : Array.Empty<string>();
        return plan.IsAffordable
            ? string.Join(" + ", hp.Concat(water).Concat(
                plan.Changes.OrderBy(c => c.Pool == PoolKind.Mana ? 0 : 1).Select(ForPoolChange)))
            : ForReason(plan.Reason);
    }

    /// <summary>
    /// Spell description for the action bar tooltip, below the cost line (which has the name, turn resource, mana and
    /// kinetic): school and delivery, range, roll, effects, requirements, what the caster gains, text.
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
            DamageEffect { AddsMight: false } d => $"{d.Damage} damage (no Might)",
            DamageEffect d => $"{d.Damage} damage",
            QuicklimeEffect q => $"a Wet unit also takes {q.FireDamage} Fire and apply Scorched; the area's water dries "
                + "without steam and its oil ignites",
            OilEffect => "the cells become oiled (oil on a fire catches at once)",
            ToxicCloudEffect => "a Toxic Cloud fills the area: Poisoned on entering or starting a turn inside",
            GainComponentEffect g => $"gain {g.Amount} {g.Component}",
            DistillEffect d => $"gain {d.Amount} Solvent from an adjacent Poisoned unit (Poisoned ends), the Toxic Cloud you "
                + "stand in (it disperses) or an adjacent wet cell (it dries)",
            ChainReactionEffect => "on a Hit, each gains every Poisoned or Corroded any enemy in the area had",
            ReactiveSalveEffect s => $"an ally within {s.Reach} has just taken damage: heal it {s.Amount} + Might",
            PullEffect p => $"pull up to {p.Cells} toward you, stopping beside you (Graze {p.GrazeCells}; collision "
                + $"{p.CollisionDamage} + Might)",
            GravityWellEffect g => $"each unit slides up to {g.Cells} toward the center, farthest first (Graze "
                + $"{g.GrazeCells}); each one moved takes {g.Damage} + Might (no collision damage)",
            DropEffect d => $"each chosen {ConditionName(d.Condition)} unit within {d.Reach} you see falls: automatic "
                + $"Hit, {d.Damage} + Might ({d.HeavyDamage} + Might if {ConditionName(d.HeavyCondition)}); each enemy "
                + $"within {d.Radius} of a landing is rolled against for {d.Shockwave}",
            AnchorEffect => "none of you and your allies within range move for the rest of that spell",
            ZoneEffect z => $"{ForAreaEffect(z.Zone)} for {z.Rounds} round ends: " + z.Zone switch
            {
                AreaEffect.Lighten => "every unit inside is Buoyant while it stays",
                AreaEffect.Press => "entering costs double movement; units inside lose Buoyant and Levitated",
                AreaEffect.GravityWell => "every unit inside slides 1 cell toward the centre at each round end",
                AreaEffect.Cyclone => "a unit that enters or ends its turn inside gets Chilled applied (no roll); entering a "
                    + "cell costs double movement; every unit inside is pulled 1 cell toward the centre at each round end",
                AreaEffect.HeatWave => "a unit that enters or ends its turn inside gets Scorched applied (no roll); "
                    + "its ice thaws into water, water boils into steam, oil ignites",
                AreaEffect.Tempest => "a unit that enters or ends its turn inside becomes Wet and Charged (no roll)",
                AreaEffect.Hush => "units inside can't cast spells, Reaction spells included",
                AreaEffect.Slipstream => "a tailwind: your side's units inside provoke no Opportunity Attacks when they "
                    + "move and get +2 to each Stride; enemies inside get −2",
                _ => "",
            },
            ShatterBonusEffect s => $"a {ConditionName(s.Condition)} target takes +{s.Bonus} and its "
                + $"{ConditionName(s.Condition)} ends (it shatters)",
            HeatingEffect => "apply Scorched (a Scorched target overloads into Overheated; an Overheated one is unaffected)",
            ChillingEffect => "apply Chilled (a Chilled target overloads into Frostbite; a Frostbitten one is unaffected; twice on a Wet one)",
            GainHeatEffect { Max: > 0 } g => (g.Fixed > 0 ? $"gain {g.Fixed} Heat, plus " : "gain ")
                + $"{g.Hit} Heat per unit Hit or Grazed (at most {g.Max})",
            GainHeatEffect g => $"gain {g.Hit + g.Fixed} Heat",
            SiphonHeatEffect s => $"ends a unit's Overheated (gain {s.OverheatedHeat} Heat) or Scorched, or puts out the "
                + $"cell's fire (gain {s.Heat} Heat)",
            BurnCellsEffect { BurnsNow: true } b => $"the cells burn for {b.Rounds} round ends; units on them take the "
                + $"burning effect at once (at most {b.MaxBurns} times from this line)",
            BurnCellsEffect b => $"every cell in the area burns for {b.Rounds} round ends",
            PushEffect p => $"push {p.Cells} (collision {p.CollisionDamage} + Might; Graze: half, you slide back "
                + $"{p.GrazeRecoil})",
            SwingEffect s => "move it to a free cell beside you that you pick (Graze or Heavy: one also beside where it "
                + $"stood); on oil or ice it slides 2 more away from you (collision {s.CollisionDamage} + Might)",
            LaunchEffect l => $"throw the ally up to {l.Cells} cells in a straight line you pick, to the farthest free "
                + $"cell; landing beside an enemy it becomes {ConditionName(l.ConditionId)}",
            WeaponStrikeEffect => "a melee weapon blow on each (weapon dice + Might; no Kinetic from the hits)",
            BounceEffect b => $"on a Hit, bounces to another enemy within {b.Range} of the first that it sees: a new "
                + $"roll for {b.Damage} + Might",
            ChargeEffect c => $"charge up to {c.Cells} cells in a straight line through enemies to a free cell (no "
                + "Opportunity Attacks, no Kinetic); each enemy passed is rolled against",
            RestoreTokensEffect r => $"regain up to {r.Tokens} action tokens spent this turn, only for Strides and weapon attacks (they give no Kinetic)",
            LoseReactionEffect => "on a Hit, it loses its reaction until its next turn",
            SurgeEffect h => $"+{h.MovePoints} movement points to each Stride this turn (no Kinetic from them)",
            MomentumStrikeEffect m => $"melee weapon hit + {m.BonusDie} per {m.KineticPerDie} Kinetic spent "
                + "(no Kinetic from the hit)",
            ApplyConditionEffect c => $"target becomes {ConditionName(c.ConditionId)}",
            DeflectEffect d => $"+{d.DefenseBonus} Defense against the projectile, recalculated (a natural-20 "
                + "Critical becomes a Hit)",
            CryoSnapEffect c => $"apply Chilled to the attacker (no roll); gain {c.Heat} Heat",
            RemoveConditionEffect r => $"ends {ConditionName(r.ConditionId)}{(r.OnGraze ? " (on a Hit or Graze)" : "")}",
            HealingEffect h => $"heal {h.Amount} + Might",
            JoltEffect j => $"the attack is lost; the attacker takes {j.Damage} + Might Electric and, still Charged, is "
                + "grounded",
            ArcStepEffect => "teleport to a free cell adjacent to the target you pick (no Opportunity Attacks)",
            ElectrifyEffect l => "the cells, and the wet cells connected to them, are electrified until the end of the "
                + $"next round: a unit that enters or starts its turn there takes {l.Damage} Electric and becomes Charged "
                + "(once per unit)",
            BallLightningEffect b => $"an orb that strikes at each of the next {b.Strikes} round ends the nearest Charged "
                + $"or Wet enemy within {b.Radius}: {b.Damage} + Might Electric",
            SlideEffect s => $"slides {s.Cells} away from you (collision {s.CollisionDamage}"
                + $"{(s.AddsMight ? " + Might" : "")})",
            CondenseEffect => "every dry cell in the area becomes wet",
            VaporizeEffect => "the wet and icy cells boil into steam; only the units on them are affected",
            RimeEffect r => $"wet cells become ice first; you gain {r.HeatPerCell} Heat per cell frozen (at most {r.MaxHeat})",
            WindEffect => "first, the steam and Toxic Cloud in the area blow away, and so does every weather zone "
                + "(Cyclone, Heat Wave, Tempest, Hush, Slipstream) whose centre is in it — the whole zone; its edge alone does nothing",
            QuenchEffect => "cancel the Scorched it applies to you and your allies in range for the rest of that spell; each "
                + "protected unit becomes Wet and you gain 1 Heat for it",
            ChosenBoilEffect b => $"ignites the oil; up to {b.MaxCells} wet cells you pick boil",
            FlareEffect { Unveils: true } f => $"lights the darkness within {f.Radius} of the target and ends Veiled "
                + "in the area",
            FlareEffect f => $"lights the darkness within {f.Radius} of the target",
            DarknessEffect => "darkness fills the area",
            MirageEffect => "the attack drops one tier",
            TransmuteEffect t => $"the state at the cell changes on its connected cells within {t.Reach} (water → oil or "
                + "ice, oil → water, ice → water), or a whole cloud (steam ↔ Toxic Cloud)",
            TransposeEffect t => $"moves up to {t.MaxCells} cells of the water, oil or ice field to the cells you pick "
                + $"within {t.Reach} of you",
            FixationEffect f => $"removes the chemical states you pick; an enemy loses them on a Hit and takes {f.Damage} "
                + $"+ Might; 1 Precipitate per 2 removed (at most {f.MaxPrecipitate})",
            ExchangeEffect => "the units holding the condition you pick lose it; the units you pick gain it",
            EquivalenceEffect q => $"the attacker receives the conditions, heat and cold meant for you and your allies "
                + $"within {q.Reach}, and half of the damage",
            SolidifyEffect s => $"up to {s.Cells} connected cells of water, ice or oil become walls "
                + $"({s.SectionHp} HP per {s.SectionCells} cells)",
            PermuteEffect => "you and the allies you pick swap places in order",
            FissionEffect f => $"+{f.PerState} per chemical state on each enemy (at most {f.MaxBonus}); then the area's "
                + "chemical states are consumed",
            _ => e.GetType().Name,
        }));
        var description = ability.Description.Length > 0 ? $"\n{ability.Description}" : "";
        var consequence = spell.CasterCondition is { } gained ? $"\nAfterwards: you become {ConditionName(gained)}" : "";
        consequence += spell.Grounds
            ? "\nOn a Hit, a Charged target is grounded: it loses Charged and gets Scorched applied"
            : "";
        consequence += spell.CheapTokens is { } cheapTokens
            ? $"\nCosts {ForTokens(cheapTokens.Tokens)} {DiscountText(cheapTokens.When)}"
            : "";
        consequence += spell.AlliesOnly ? "\nAffects only you and your allies in the area" : "";
        consequence += spell.ChoosesUnits
            ? "\nYou choose the units it affects (none chosen: every enemy); chosen allies aren't rolled against"
            : "";
        consequence += spell.EnemiesOnly ? "\nAffects only enemies in the area" : "";
        consequence += spell.SpendsTargetCondition && spell.TargetCondition is { } spent
            ? $"\nSpends the target's {ConditionName(spent)}"
            : spell.Cost is ChargeCost charge
                ? $"\nDraws {charge.Draw} {ConditionName(charge.ConditionId)}: yours or units' within {charge.Reach}"
            : spell.Cost is DiscountedCost { Cheap: var cheap, When: var when }
                ? $"\nCosts {ForListedCost(cheap)} {DiscountText(when)}"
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
            : spell.AreaCondition is { } only ? $"\nOnly the {ConditionName(only)} units in the area"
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
    /// Heat the caster could gain (Endothermic Cone), e.g.
    /// <c>Flashpoint reaches 2:\nAsh-Kin Marauder: Hit 55% · Graze 20%\nVanguard (ally!): Hit 60% · Graze 20%\n5–14 dmg
    /// (Graze: half)</c>.
    /// </summary>
    public static string ForArea(Unit caster, AbilityDefinition spell, AreaPreview preview, IReadOnlyBattleState state)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(spell);
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(state);
        var data = spell.Spell ?? throw new ArgumentException($"'{spell.Id}' is not a spell.", nameof(spell));
        var reached = preview.Units.Count(p => !state.GetUnit(p.Unit).IsObject);
        var gain = data.Effects.OfType<GainHeatEffect>()
            .Sum(g => (g.Max > 0 ? Math.Min(g.Hit * reached, g.Max) : g.Hit * reached) + g.Fixed);
        var gained = gain > 0 && caster.HasPool(PoolKind.Heat) ? $"\nGain up to {gain} Heat" : "";
        if (preview.Units.Count == 0)
        {
            return $"{spell.Name} reaches nobody here{gained}";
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
            + $"{(conditions.Length > 0 ? $"\n{conditions}" : "")}{gained}";
    }

    /// <summary>
    /// The pick step of Flashpoint (Rulebook §12), e.g.
    /// <c>Picked 1 of up to 2 cells — click a highlighted cell, or the target to cast</c>.
    /// </summary>
    public static string ForPicking(int picked, int max) =>
        $"Picked {picked} of up to {max} cells — click a highlighted cell, or the target to cast";

    /// <summary>The unit pick of Levitate and Drop (Rulebook §11).</summary>
    public static string ForUnitPicking(int picked) =>
        $"Units: {picked} chosen — click units to choose them, or the target again to cast (none chosen: every enemy)";

    /// <summary>An area effect's name in Rulebook terms (<c>ToxicCloud</c> → <c>Toxic Cloud</c>).</summary>
    public static string ForAreaEffect(AreaEffect effect) => effect switch
    {
        AreaEffect.ToxicCloud => "Toxic Cloud",
        AreaEffect.BallLightning => "Ball Lightning",
        AreaEffect.Lighten => "Lighten zone",
        AreaEffect.Press => "Press zone",
        AreaEffect.GravityWell => "Gravity Well",
        AreaEffect.HeatWave => "Heat Wave",
        AreaEffect.Slipstream => "Slipstream",
        _ => effect.ToString(),
    };

    /// <summary>When a refill spell is cheaper (Rulebook §16).</summary>
    public static string DiscountText(CostDiscount when) => when switch
    {
        CostDiscount.NearHeat => "within 1 of a burning cell or a Scorched or Overheated unit",
        _ => "on or next to ice, or while Chilled",
    };

    /// <summary>A component's hover text (Rulebook §9.8): its amount and that it is full again every combat.</summary>
    public static string ForComponent(string name, ResourcePool pool)
    {
        ArgumentNullException.ThrowIfNull(pool);
        return $"{name} {pool.Value}/{pool.Max}: spent by Chemistry spells; full again at every combat's start and end";
    }

    /// <summary>A cost's listed Mana and components (<c>1 Mana</c>, <c>1 Catalyst + 1 Mana</c>).</summary>
    private static string ForListedCost(EnergyCost cost) => cost switch
    {
        ComponentCost c => string.Join(" + ", c.Components.Select(p => $"{p.Delta} {p.Pool}").Append($"{c.Mana} Mana")),
        ManaCost m => $"{m.Mana} Mana",
        _ => cost.ToString(),
    };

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
            DeflectEffect => "when a physical projectile would Hit, Graze or Crit you or an adjacent ally",
            CryoSnapEffect => "after an enemy's melee attack Hits or Grazes you",
            JoltEffect => "before an enemy attacks you in melee",
            QuenchEffect => "when a spell is about to apply Scorched to you or an ally in range",
            AnchorEffect => "when another unit is about to shove, pull or slide you or an adjacent ally",
            MirageEffect => "when an attack or area spell would Hit, Graze or Crit you or an ally in range",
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
        ValidationReason.InvalidDestination => "Can't get there: pick one of the highlighted cells",
        ValidationReason.Blinded => "Blind: no ranged attacks",
        ValidationReason.NoChargeToSpend => "No Charged unit within 2 (you included) to spend",
        ValidationReason.TargetVeiled => "Veiled: only targetable from an adjacent cell",
        ValidationReason.TargetInDarkness => "In darkness: can't be targeted at range from outside it",
        ValidationReason.NotUsable => "Can't be used",
        ValidationReason.NoEffect => "It would do nothing now",
        ValidationReason.ReactionPending => "Waiting for a reaction",
        ValidationReason.NoReactionPending => "No reaction to answer",
        ValidationReason.NotYourReaction => "Not this unit's reaction",
        ValidationReason.ReactionOnly => "Reaction: used when its trigger happens",
        ValidationReason.NoMeleeAttack => "Needs a melee weapon",
        ValidationReason.TargetLacksCondition => "The target isn't in the needed state",
        ValidationReason.SecondTargetMissing => "Pick the second target",
        ValidationReason.TargetsOutOfSight => "The targets can't see each other",
        ValidationReason.TargetsTooFar => "The targets are too far apart",
        ValidationReason.Levitated => "No melee attacks by or at a Levitated unit",
        ValidationReason.InvalidChosenCell => "Pick one of the highlighted cells",
        ValidationReason.InvalidOption => "That choice isn't offered here",
        ValidationReason.NotConnected => "The picked cells must touch each other",
        ValidationReason.NothingChosen => "Click, then pick the cells",
        ValidationReason.InvalidReactionChoice => "One reaction per hero, each spell once",
        ValidationReason.NotInCombat => "Only in combat",
        ValidationReason.InCombat => "Not during combat",
        ValidationReason.NotInParty => "Not a party member",
        ValidationReason.NotEnoughComponents => "Not enough Catalyst, Solvent or Precipitate",
        ValidationReason.NoSuchDrop => "Already taken",
        ValidationReason.NotAVendor => "Not a vendor",
        ValidationReason.NotForSale => "Not for sale here",
        ValidationReason.SoldOut => "Sold out",
        ValidationReason.NotEnoughGold => "Not enough gold",
        ValidationReason.InvalidRecipient => "Pick another hero",
        ValidationReason.InvalidAmount => "Not that many",
        ValidationReason.AlreadyStabilized => "Already stabilized",
        ValidationReason.NoSalve => "No Vitality Salve in your bag",
        ValidationReason.Silenced => "Silenced: no spells",
        ValidationReason.SpellAlreadyCast => "Already cast this turn",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown validation reason."),
    };

    /// <summary>
    /// A paid pool change in Rulebook terms (§9.2), e.g. <c>4 Kinetic</c>, <c>2 Mana</c>, <c>2 Heat</c>.
    /// </summary>
    public static string ForPoolChange(PoolChange change) => change.Pool switch
    {
        PoolKind.Mana => $"{-change.Delta} Mana",
        PoolKind.Kinetic => $"{-change.Delta} Kinetic",
        PoolKind.Heat => $"{-change.Delta} Heat",
        PoolKind.Catalyst or PoolKind.Solvent or PoolKind.Precipitate => $"{-change.Delta} {change.Pool}",
        _ => change.ToString(),
    };


    private static string ConsumableEffectText(ConsumableEffect effect) => effect switch
    {
        RestoreManaEffect m => $"+{m.Mana} mana (up to your max)",
        HealEffect h => $"heals {h.Amount} HP (up to your max)",
        RouseEffect => "gets an Unconscious ally up with 1 HP (outside combat; click the ally)",
        GainKineticEffect k => $"+{k.Amount} Kinetic (a gain: at the maximum you become Charged; in combat)",
        TemperEffect t => $"+{t.Amount} Heat (a gain, up to your maximum; in combat)",
        GainConditionEffect c => $"you gain {ConditionName(c.ConditionId)} (in combat)",
        _ => effect.GetType().Name,
    };

    /// <summary>The use cost of a consumable in combat, e.g. <c> · costs ◆</c>; <c> · free</c> when it costs nothing.</summary>
    private static string UseCostText(ItemUseCost cost) =>
        cost.Tokens == 0 ? " · free" : $" · costs {new string('◆', cost.Tokens)}";

    private static string Signed(int value) => value < 0 ? $"{value}" : $"+{value}";
}
