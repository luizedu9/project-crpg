using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Rejects malformed battle setups with exceptions (programmer/content errors, PROJECT_SPEC §10 "fail loudly").</summary>
internal static class SetupValidator
{
    /// <summary>Throws <see cref="ArgumentException"/> describing the first problem in <paramref name="setup"/>.</summary>
    internal static void Validate(BattleSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(setup.Map);
        ArgumentNullException.ThrowIfNull(setup.Units);
        var ids = new HashSet<UnitId>();
        var cells = new HashSet<Crpg.Core.Grid.GridPos>();
        foreach (var placement in setup.Units)
        {
            Require(ids.Add(placement.Id), $"Duplicate unit id '{placement.Id}'.");
            Require(setup.Map.IsWalkable(placement.Position), $"Unit '{placement.Id}' starts on a non-walkable cell {placement.Position}.");
            Require(cells.Add(placement.Position), $"Two units start on {placement.Position}.");
            Require(placement.PatrolRadius >= 0, $"Unit '{placement.Id}' has a negative patrol radius.");
            Require(
                !placement.Hidden || (placement.Faction == Units.Faction.Enemy && setup.Mode == BattleMode.Exploration),
                $"Unit '{placement.Id}' is hidden but isn't an enemy of an exploration encounter (Rulebook §18).");
            ValidateDefinition(placement, setup.Rules ?? Abilities.RulesConfig.Default);
        }

        var levels = (setup.Rules ?? Abilities.RulesConfig.Default).Levels;
        Require(
            setup.HeroLevel >= 1 && setup.HeroLevel <= levels.MaxLevel,
            $"Hero level {setup.HeroLevel} is outside 1..{levels.MaxLevel} (Rulebook §3.4).");
        Require(
            setup.Mode == BattleMode.Exploration
                || setup.Units.All(u => u.Faction != Units.Faction.Neutral || u.Definition.IsObject),
            "Neutral characters only appear in exploration encounters (Rulebook §18).");
        foreach (var placement in setup.Units)
        {
            var shop = placement.Definition.Shop;
            Require(
                shop.Count == 0 || (placement.Faction == Units.Faction.Neutral && !placement.Definition.IsObject),
                $"Unit '{placement.Id}' sells items but isn't a neutral character (Rulebook §8.7).");
            Require(
                shop.All(o => o.Price >= 0 && o.Stock >= 1 && o.Quantity >= 1)
                    && shop.Select(o => o.Id).Distinct().Count() == shop.Count,
                $"Unit '{placement.Id}' has a shop offer with a negative price, no stock, an empty bundle or a repeated item.");
            Require(placement.Definition.Gold >= 0, $"Unit '{placement.Id}' starts with negative gold.");
            Require(placement.Definition.XpReward >= 0, $"Unit '{placement.Id}' has a negative XP reward.");
        }

        Require(!setup.Campaign || setup.Mode == BattleMode.Exploration, "Only exploration encounters are campaign maps.");
        var factions = setup.Units.Select(u => u.Faction).Distinct().Count();
        Require(factions >= 2, "A battle needs units from at least two factions.");
        foreach (var cell in setup.Water ?? [])
        {
            Require(setup.Map.IsWalkable(cell), $"Water on a non-walkable cell {cell}.");
        }
    }

    private static void ValidateDefinition(UnitPlacement placement, Abilities.RulesConfig rules)
    {
        var definition = placement.Definition;
        Require(definition.MaxHp > 0, $"Unit '{placement.Id}' has base MaxHp {definition.MaxHp}; must be positive.");
        Require(
            definition.Attributes.Values.All(v => v >= 0 && v <= rules.Attributes.Max),
            $"Unit '{placement.Id}' has an attribute outside 0..{rules.Attributes.Max}: {definition.Attributes}.");
        Require(definition.Stride >= 0, $"Unit '{placement.Id}' has negative Stride.");
        Require(definition.MaxMana >= 0, $"Unit '{placement.Id}' has negative MaxMana.");
        Require(
            definition.KnownSpells.All(s => s.IsSpell),
            $"Unit '{placement.Id}' lists a non-spell ability among its spells.");
        Require(
            definition.Weapons.SelectMany(w => w.Abilities).All(a => a.Source == Abilities.AbilitySource.Weapon)
                && definition.InnateAbilities.All(a => a.Source == Abilities.AbilitySource.Innate),
            $"Unit '{placement.Id}' has a weapon ability not marked Weapon or an innate ability not marked Innate.");
        ValidateItems(placement, rules);
        var abilities = definition.AllAbilities;
        Require(
            abilities.Select(a => a.Id).Distinct().Count() == abilities.Count,
            $"Unit '{placement.Id}' has duplicate ability ids.");
        foreach (var ability in abilities)
        {
            Require(
                ability.MinRange >= 0 && ability.MaxRange >= ability.MinRange,
                $"Ability '{ability.Id}' of '{placement.Id}' has invalid range {ability.MinRange}..{ability.MaxRange}.");
            // Rulebook §4.6: ranged weapons start at 2; spells use the range printed in their school's table (Utility
            // spells such as Weigh Down 1–6, and Drop 1–8)
            Require(
                ability.Delivery != Abilities.Delivery.Ranged || ability.IsSpell
                    || ability.MinRange >= rules.RangedMinRange,
                $"Ranged ability '{ability.Id}' of '{placement.Id}' has MinRange {ability.MinRange}; ranged weapons " +
                $"start at {rules.RangedMinRange} (they cannot target adjacent units).");
            Require(
                ability.IsSpell == ability.Spell is not null,
                $"Ability '{ability.Id}' of '{placement.Id}' must have spell data exactly when its kind is Spell.");
            Require(
                ability.IsSpell || !ability.IsReaction,
                $"Ability '{ability.Id}' of '{placement.Id}' costs the reaction; only spells can be reactions.");
            if (ability.Spell is { } spell)
            {
                // Rulebook §9.2: a Kinetic spell costs kinetic or produces it (Brace); Thermal spells cost mana, or
                // Heat and mana (Rulebook §9.5), and so do Atmosphere spells (§13); Chemistry spells mana, or
                // components and mana, either maybe cheaper near heat (Rulebook §9.8, §16).
                var producesKinetic = spell.Effects.Any(e =>
                    (e is Magic.ApplyConditionEffect gives && rules.Conditions.All.FirstOrDefault(c => c.Id == gives.ConditionId)
                        is { } condition && condition.Effects.Any(ce => ce is Conditions.AbsorbsImpact)));
                Require(
                    spell.School == Magic.SpellSchool.Kinetic
                        ? spell.Cost is Magic.ResourceAndManaCost { Kind: Magic.EnergyKind.Kinetic }
                            or Magic.AllKineticAndManaCost
                            || (spell.Cost is Magic.ManaCost && producesKinetic)
                        : spell.School == Magic.SpellSchool.Gravity
                            ? spell.Cost is Magic.ResourceAndManaCost { Kind: Magic.EnergyKind.Kinetic } or Magic.ManaCost
                        : spell.School == Magic.SpellSchool.Electric ? spell.Cost is Magic.ManaCost or Magic.ChargeCost
                        : spell.School == Magic.SpellSchool.Atmosphere
                            ? spell.Cost is Magic.ManaCost or Magic.ResourceAndManaCost { Kind: Magic.EnergyKind.Heat }
                        : spell.School == Magic.SpellSchool.Waves
                            ? spell.Cost is Magic.ManaCost or Magic.ChargeCost
                        : spell.School == Magic.SpellSchool.Chemistry
                            ? spell.Cost is Magic.ManaCost or Magic.ComponentCost or Magic.DiscountedCost
                        : spell.School == Magic.SpellSchool.Transmutation
                            ? spell.Cost is Magic.ManaCost or Magic.ComponentCost
                        : spell.School == Magic.SpellSchool.Thermal
                            ? spell.Cost is Magic.ManaCost or Magic.ResourceAndManaCost { Kind: Magic.EnergyKind.Heat }
                        : spell.Cost is Magic.ManaCost,
                    $"Spell '{ability.Id}' of '{placement.Id}' must cost mana, and kinetic for the Kinetic school " +
                    "unless it produces kinetic; Gravity spells kinetic and mana, or mana; Thermal spells mana, or Heat and " +
                    "mana; Electric spells mana, or a Draw and mana; Atmosphere spells mana, or Heat and mana; " +
                    "Waves spells mana, or a Draw and mana; Transmutation spells mana, or components and mana; Chemistry spells mana, or " +
                    "components and mana.");
                Require(
                    spell.Cost is not Magic.ComponentCost components
                        || (components is { Catalyst: >= 0, Solvent: >= 0, Precipitate: >= 0 }
                            && components.Catalyst + components.Solvent + components.Precipitate > 0),
                    $"Spell '{ability.Id}' of '{placement.Id}' costs components, so it needs at least one, none negative.");
                Require(
                    spell.CheapTokens is not { } cheap || cheap.Tokens is >= 1 and <= 3,
                    $"Spell '{ability.Id}' of '{placement.Id}' has a token discount outside 1 to 3.");
                Require(
                    spell.Cost is not Magic.ChargeCost { FromArea: true }
                        || (spell.School == Magic.SpellSchool.Waves && spell.Area is not null),
                    $"Spell '{ability.Id}' of '{placement.Id}' draws from its area, so it must be a Waves area spell.");
                Require(
                    !(spell.EnemiesOnly && spell.AlliesOnly),
                    $"Spell '{ability.Id}' of '{placement.Id}' can't affect only enemies and only allies.");
                Require(
                    !spell.SpendsTargetCondition || spell.TargetCondition is not null,
                    $"Spell '{ability.Id}' of '{placement.Id}' spends its target's condition, so it needs a target condition.");
                Require(
                    !spell.SecondTarget || (spell.Area is null && !ability.IsReaction
                        && ability.TargetRule is not (Abilities.TargetRule.Cell or Abilities.TargetRule.Self)),
                    $"Two-target spell '{ability.Id}' of '{placement.Id}' must target units, without an area.");
                Require(
                    spell.Tier >= 0 && spell.Tier <= rules.Levels.TierLevels.Count,
                    $"Spell '{ability.Id}' of '{placement.Id}' has tier {spell.Tier}; tiers are 0 (none) to {rules.Levels.TierLevels.Count}.");
                Require(
                    spell.PairRange >= 0 && (spell.PairRange == 0 || spell.SecondTarget),
                    $"Spell '{ability.Id}' of '{placement.Id}' has a pair range, so it needs two targets.");
                Require(
                    !spell.Effects.Any(e => e is Magic.GravityWellEffect) || spell.Area is not null,
                    $"Gravity Well spell '{ability.Id}' of '{placement.Id}' needs an area.");
                Require(
                    !spell.Effects.Any(e => e is Magic.DropEffect)
                        || (spell.ChoosesUnits && spell.Area is null && ability.TargetRule == Abilities.TargetRule.Self),
                    $"Drop spell '{ability.Id}' of '{placement.Id}' is cast on its caster, chooses its units and has no area.");
                Require(
                    !spell.ChoosesUnits || spell.Area is not null || spell.Effects.Any(e => e is Magic.DropEffect),
                    $"Spell '{ability.Id}' of '{placement.Id}' chooses its units, so it needs an area (or to be Drop).");
                Require(
                    spell.Effects.OfType<Magic.ZoneEffect>().All(z => z.Rounds >= 1 && spell.Area is not null
                        && z.Zone is Terrain.AreaEffect.Lighten or Terrain.AreaEffect.Press or Terrain.AreaEffect.GravityWell
                            or Terrain.AreaEffect.Downpour or Terrain.AreaEffect.HeatWave or Terrain.AreaEffect.Tempest
                            or Terrain.AreaEffect.Hush),
                    $"Zone spell '{ability.Id}' of '{placement.Id}' needs an area, a gravity or weather zone and at least one round.");
                Require(
                    !spell.Effects.Any(e => e is Magic.CondenseEffect or Magic.VaporizeEffect or Magic.RimeEffect)
                        || spell.Area is not null,
                    $"Spell '{ability.Id}' of '{placement.Id}' condenses, vaporizes or rimes an area, so it needs one.");
                Require(
                    !spell.Effects.Any(e => e is Magic.WindEffect)
                        || (spell.Area is null && ability.TargetRule == Abilities.TargetRule.Cell),
                    $"Wind spell '{ability.Id}' of '{placement.Id}' is aimed at a cell (its direction) and has no area.");
                Require(
                    !spell.Effects.OfType<Magic.ZoneEffect>().Any(z => z.Zone == Terrain.AreaEffect.GravityWell)
                        || spell.Effects.Any(e => e is Magic.GravityWellEffect),
                    $"Spell '{ability.Id}' of '{placement.Id}' makes a Gravity Well zone, so it needs the well's draw.");
                Require(
                    spell.JumpRange >= 0 && (spell.JumpRange == 0
                        || (spell.Conductor is not null && spell.MaxJumps > 0 && spell.JumpDamage is not null)),
                    $"Spell '{ability.Id}' of '{placement.Id}' jumps, so it needs a conductor condition, a jump count " +
                    "and jump damage.");
                Require(
                    spell.Area is null || ((ability.TargetRule is Abilities.TargetRule.Cell or Abilities.TargetRule.Self
                            || spell.TargetCondition is not null)
                        && !ability.IsReaction),
                    $"Area spell '{ability.Id}' of '{placement.Id}' must target a cell, its caster or a unit with its " +
                    "target condition (Flare), and not be a reaction.");
                Require(
                    !spell.SparesCaster || spell.Area is not null,
                    $"Spell '{ability.Id}' of '{placement.Id}' spares its caster, so it needs an area.");
                var reactionEffects = spell.Effects.Count(e => e is Magic.ReactionEffect);
                Require(
                    ability.IsReaction ? reactionEffects == 1 && spell.Effects.Count == 1 : reactionEffects == 0,
                    $"Spell '{ability.Id}' of '{placement.Id}': a reaction spell has exactly one reaction effect and " +
                    "nothing else; other spells have none.");
            }
        }
    }

    /// <summary>Rulebook §8: unique ids, valid quantities, equipment that exists and fits, free left hand under two-handed weapons.</summary>
    private static void ValidateItems(UnitPlacement placement, Abilities.RulesConfig rules)
    {
        var definition = placement.Definition;
        var id = placement.Id;
        Require(definition.Items.All(s => s?.Item is not null), $"Unit '{id}' has an empty item entry.");
        Require(
            definition.Items.Select(s => s.Id).Distinct().Count() == definition.Items.Count,
            $"Unit '{id}' carries two items with the same id.");
        foreach (var stack in definition.Items)
        {
            Require(stack.Quantity >= 1, $"Item '{stack.Id}' of '{id}' has quantity {stack.Quantity}; must be at least 1.");
            Require(
                stack.Item.Stackable || stack.Quantity == 1,
                $"Item '{stack.Id}' of '{id}' doesn't stack but has quantity {stack.Quantity}.");
            if (stack.Item is AmmunitionDefinition ammo)
            {
                Require(
                    ammo.OnHit.All(e => e is Magic.HeatingEffect),
                    $"Ammunition '{ammo.Id}' of '{id}' has an unsupported on-hit effect (only a heating effect for now).");
            }

            if (stack.Item is GearDefinition gear)
            {
                Require(
                    gear.Slots.Count > 0 && gear.Slots.All(s => s is not (EquipmentSlot.RightHand or EquipmentSlot.Ammunition)),
                    $"Gear '{gear.Id}' of '{id}' must fit a body slot or the left hand.");
                Require(
                    gear.Bonuses is { Defense: >= 0, KineticPerStride: >= 0, HeatMax: >= 0, JumpRange: >= 0, ComponentMax: >= 0 },
                    $"Gear '{gear.Id}' of '{id}' has a negative bonus (only Stride may be negative).");
            }

            if (stack.Item is ConsumableDefinition consumable)
            {
                Require(consumable.Effects.Count > 0, $"Consumable '{consumable.Id}' of '{id}' has no effect.");
                Require(
                    consumable.Effects.All(e => e is RestoreManaEffect { Mana.Min: > 0 } or HealEffect { Amount.Min: > 0 }
                        or RouseEffect or GainKineticEffect { Amount: > 0 } or TemperEffect { Amount: > 0 }
                        or GainConditionEffect),
                    $"Consumable '{consumable.Id}' of '{id}' has an unsupported effect (mana or healing dice, at least 1; "
                    + "kinetic or Heat, at least 1).");
                foreach (var gain in consumable.Effects.OfType<GainConditionEffect>())
                {
                    Require(
                        rules.Conditions.All.Any(c => c.Id == gain.ConditionId),
                        $"Consumable '{consumable.Id}' of '{id}' gives unknown condition '{gain.ConditionId}'.");
                }
                Require(
                    !consumable.Effects.Any(e => e is RouseEffect) || consumable.Effects.Count == 1,
                    $"Consumable '{consumable.Id}' of '{id}' mixes rousing with other effects.");
                Require(
                    consumable.Cost is { Tokens: >= 0 },
                    $"Consumable '{consumable.Id}' of '{id}' has a negative cost.");
            }
        }

        var equipment = definition.StartingEquipment;
        Require(
            equipment.Values.Distinct().Count() == equipment.Count,
            $"Unit '{id}' equips the same item in two slots.");
        foreach (var (slot, itemId) in equipment)
        {
            var item = definition.Items.FirstOrDefault(s => s.Id == itemId)?.Item;
            Require(item is not null, $"Unit '{id}' equips '{itemId}' in {slot} but does not carry it.");
            Require(item!.Fits(slot), $"Unit '{id}' equips '{itemId}' in {slot}, a slot it doesn't fit.");
        }

        var twoHanded = definition.StartingWeapon?.TwoHanded == true;
        Require(
            !twoHanded || !equipment.ContainsKey(EquipmentSlot.LeftHand),
            $"Unit '{id}' holds a two-handed weapon and something in the left hand.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new ArgumentException(message, "setup");
        }
    }
}
