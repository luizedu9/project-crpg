using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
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

    /// <summary>The unit sheet's Mana icon (Rulebook §3.2, §9.3).</summary>
    public static string ForManaIcon(ResourcePool mana)
    {
        ArgumentNullException.ThrowIfNull(mana);
        return $"Mana {mana.Value}/{mana.Max}\nSpells spend it. Base + 2 × Intellect.";
    }

    /// <summary>The unit sheet's Kinetic icon (Rulebook §9.4).</summary>
    public static string ForKineticIcon(ResourcePool kinetic)
    {
        ArgumentNullException.ThrowIfNull(kinetic);
        return $"Kinetic {kinetic.Value}/{kinetic.Max}\nStrides (+2 once each; not circling inside an enemy's reach) and weapon attacks build it; " +
            "Kinetic and Gravity spells spend it. It never decays and resets to 0 after combat.";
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
            $"{c.Definition.Name}{(c.Stacks > 1 || c.Definition.Stacks ? $" ×{c.Stacks}" : "")} ({ForDuration(c)}): {Crpg.Core.Dice.DiceText.Stepped(c.Definition.Description, c.DiceSteps)}"));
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
            GroundState.Burning => $"entering or starting a turn here: {BurningDice(state, cell)} Fire and apply Scorched; lights within 1",
            _ => "",
        }));
        var effects = state.AreaEffects.At(cell).Select(a => Line(ForAreaEffect(a), state.AreaEffects.RoundsLeft(cell, a), a switch
        {
            AreaEffect.Steam => "blocks ranged lines through it; Blind inside",
            AreaEffect.ToxicCloud => "entering or starting a turn inside: Poisoned (no roll); doesn't block sight",
            AreaEffect.Darkness => "units outside can't target units inside at range",
            AreaEffect.Electrified => "entering or starting a turn here: Electric damage and Charged, once per Electrify",
            AreaEffect.BallLightning => "an orb: strikes every Charged or Wet enemy within 3 at the round's end",
            AreaEffect.GravityWell => "at each round end, every unit inside slides 1 cell toward the centre",
            AreaEffect.Cyclone => "entering or ending a turn inside: apply Chilled (no roll); entering costs double movement; at each round end, every unit inside is pulled 1 cell toward the centre",
            AreaEffect.HeatWave => "entering or ending a turn inside: apply Scorched (no roll); ice thaws, water boils into steam",
            AreaEffect.Tempest => "entering or ending a turn inside: Wet and Charged (no roll)",
            AreaEffect.Hush => "silence: units inside can't cast spells, Reaction spells included",
            AreaEffect.Slipstream => Tailwind.Side(state, cell) is Faction.Enemy
                ? "the enemies' tailwind: their moves provoke no Opportunity Attacks, Stride +2; yours −2"
                : "your tailwind: your units' moves provoke no Opportunity Attacks, Stride +2; enemies −2",
            AreaEffect.WarpField => Warp.Side(state, cell) is Faction.Enemy
                ? "the enemies' field: your projectiles and ranged spells crossing it −2; theirs from inside +2, ignoring line of sight"
                : "your field: enemy projectiles and ranged spells crossing it −2; yours from inside +2, ignoring line of sight",
            _ => "",
        } + Centre(a)));
        return string.Join("\n", ground.Concat(effects));

        string Centre(AreaEffect zone) => WeatherCentre.Of(state, cell, zone) is { } centre
            ? $" — centre ({centre.X}, {centre.Y}): only Wind over the centre blows it away"
            : "";

        static string Line(string name, int? rounds, string text) =>
            rounds is > 0 ? $"{name} ({rounds} round {(rounds == 1 ? "end" : "ends")}): {text}" : $"{name}: {text}";
    }

    /// <summary>A burning cell's damage dice, at the level of the unit that lit it (Rulebook §3.4), e.g. <c>1d6</c>.</summary>
    private static DiceExpression BurningDice(IReadOnlyBattleState state, GridPos cell) =>
        state.Rules.Terrain.BurningDamage.Stepped(
            state.Ground.DiceSteps(cell, GroundState.Burning), state.Rules.Levels.SidesPerDiceStep);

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
        var type = ability is null ? "" : $" {ability.DamageType}";
        var damage = preview.MaxDamage > 0 ? $" · {preview.MinDamage}–{preview.MaxDamage}{type} dmg" : "";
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
            AmmunitionDefinition a => $"{a.AmmoType}" + (a.BonusDamage is { } bonus ? $" · +{bonus} Physical damage" : "")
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
            parts.Add($"{Signed(bonuses.KineticPerStride)} Kinetic from each Stride action");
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
    /// the school's resource): school and delivery, range and roll, then the spell's one line of text.
    /// </summary>
    public static string ForSpell(AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        var spell = ability.Spell ?? throw new ArgumentException($"'{ability.Id}' is not a spell.", nameof(ability));
        var range = ability.MinRange == ability.MaxRange ? $"{ability.MaxRange}" : $"{ability.MinRange}–{ability.MaxRange}";
        var kind = ability.Delivery == Delivery.Melee ? "melee" : "ranged";
        var roll = ability.IsReaction ? "Reaction"
            : spell.Area is { } noRoll && ability.Attack == AttackAttribute.None ? $"{ForArea(noRoll)} · no roll"
            : spell.Area is { } area ? $"{ForArea(area)} · d20 vs Defense per unit"
            : ability.Attack == AttackAttribute.None ? "no roll"
            : spell.SecondTarget ? "d20 vs Defense per target"
            : "d20 vs Defense against enemies";
        var description = ability.Description.Length > 0 ? $"\n{ability.Description}" : "";
        return $"{spell.School} · {kind}\nRange {range} · {roll}{description}";
    }

    /// <summary>
    /// What an area cast would reach (Rulebook §4.7, §2.4), from <see cref="BattleEngine.PreviewArea"/>: one line per unit
    /// with its Hit and Graze chances (allies marked; objects and willing allies: no roll), the damage range and the
    /// Heat the caster could gain (Endothermic Cone), e.g.
    /// <c>Flashpoint reaches 2:\nAsh-Kin Marauder: Hit 55% · Graze 20%\nVanguard (ally!): Hit 60% · Graze 20%\n5–14 Fire
    /// dmg (Graze: half)</c>.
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
            ? $"\n{preview.MinDamage}–{preview.MaxDamage} {spell.DamageType} dmg{(preview.Units.Any(u => u.Rolled) ? " (Graze: half)" : "")}"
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
        $"Picked {picked} of up to {max} cells — click a highlighted cell; Done (or the target) casts";

    /// <summary>An area effect's name in Rulebook terms (<c>ToxicCloud</c> → <c>Toxic Cloud</c>).</summary>
    public static string ForAreaEffect(AreaEffect effect) => effect switch
    {
        AreaEffect.ToxicCloud => "Toxic Cloud",
        AreaEffect.BallLightning => "Ball Lightning",
        AreaEffect.GravityWell => "Gravity Well",
        AreaEffect.HeatWave => "Heat Wave",
        AreaEffect.Slipstream => "Slipstream",
        AreaEffect.WarpField => "Warp Field",
        _ => effect.ToString(),
    };

    /// <summary>A component's hover text (Rulebook §9.8): its amount and that it is full again every combat.</summary>
    public static string ForComponent(string name, ResourcePool pool)
    {
        ArgumentNullException.ThrowIfNull(pool);
        return $"{name} {pool.Value}/{pool.Max}: spent by Chemistry spells; full again at every combat's start and end";
    }

    /// <summary>
    /// The Charged pick of a Light spell (Rulebook §15): <c>Charged: click the unit that pays, or the target to cast
    /// (the nearest yours first)</c>.
    /// </summary>
    public static string ForChargePicking() =>
        "Charged: click the unit that pays; Done (or the target) casts (yours first, then an ally's, then an enemy's)";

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
        RayArea r => $"line of {r.Length} through the cell, any angle",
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
            JoltEffect => "when an enemy steps into your melee reach",
            QuenchEffect => "when a spell is about to apply Scorched to you or an ally in range",
            AnchorEffect => "when another unit is about to shove, pull or slide you or an adjacent ally",
            MirageEffect => "when an attack or area spell would Hit, Graze or Crit you",
            ReactiveSalveEffect => "after an ally in range takes damage",
            EquivalenceEffect => "when an enemy's attack or spell is about to give you or an ally in range a condition",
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
    /// Ability summary, e.g. <c>Hurl: ranged 1–6, 1d6 + Might Physical (thrown, weapon lost)</c>; without the name
    /// (under a cost line, which already has it) <c>Ranged 1–6, 1d6 + Might Physical (thrown, weapon lost)</c>. Spells: <see cref="ForSpell"/>.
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
            : ability.ChargeReach is { } reach
                ? $" (needs a Charged unit within {reach}: spends one Charged, yours first, else the nearest)"
            : "";
        var summary = $"{kind} {range}, {ability.Damage} + Might {ability.DamageType}{thrown}";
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
        ValidationReason.NoChargeToSpend => "No Charged unit in reach (you included) to spend",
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
