using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Rejects malformed battle setups with exceptions (programmer/content errors, spec §10 "fail loudly").</summary>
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
            ValidateDefinition(placement, setup.Rules ?? Abilities.RulesConfig.Default);
        }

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
        Require(definition.Speed >= 0, $"Unit '{placement.Id}' has negative Speed.");
        Require(definition.Mass > 0, $"Unit '{placement.Id}' has Mass {definition.Mass}; must be positive.");
        Require(definition.MaxMana >= 0, $"Unit '{placement.Id}' has negative MaxMana.");
        Require(
            definition.KnownSpells.All(s => s.IsSpell),
            $"Unit '{placement.Id}' lists a non-spell ability among its spells.");
        Require(
            definition.Weapons.SelectMany(w => w.Abilities).All(a => a.Source == Abilities.AbilitySource.Weapon)
                && definition.InnateAbilities.All(a => a.Source == Abilities.AbilitySource.Innate),
            $"Unit '{placement.Id}' has a weapon ability not marked Weapon or an innate ability not marked Innate.");
        ValidateItems(placement);
        var abilities = definition.AllAbilities;
        Require(
            abilities.Select(a => a.Id).Distinct().Count() == abilities.Count,
            $"Unit '{placement.Id}' has duplicate ability ids.");
        foreach (var ability in abilities)
        {
            Require(
                ability.MinRange >= 0 && ability.MaxRange >= ability.MinRange,
                $"Ability '{ability.Id}' of '{placement.Id}' has invalid range {ability.MinRange}..{ability.MaxRange}.");
            Require(
                ability.Delivery != Abilities.Delivery.Ranged || ability.IsReaction
                    || ability.MinRange >= rules.RangedMinRange,
                $"Ranged ability '{ability.Id}' of '{placement.Id}' has MinRange {ability.MinRange}; ranged abilities " +
                $"start at {rules.RangedMinRange} (they cannot target adjacent units).");
            Require(
                ability.IsSpell == ability.Spell is not null,
                $"Ability '{ability.Id}' of '{placement.Id}' must have spell data exactly when its kind is Spell.");
            Require(
                ability.IsSpell || !ability.IsReaction,
                $"Ability '{ability.Id}' of '{placement.Id}' costs the reaction; only spells can be reactions.");
            if (ability.Spell is { } spell)
            {
                // MAGIC_SPEC §4: a Kinetic spell costs kinetic or produces it (Absorb Impact); Thermal spells cost mana, and
                // may pay heat or cold — then they have no thermal consequence (§4.2).
                var producesKinetic = spell.Effects.Any(e => e is Magic.AbsorbEffect);
                Require(
                    spell.School == Magic.SpellSchool.Kinetic
                        ? spell.Cost is Magic.ResourceAndManaCost { Kind: Magic.EnergyKind.Kinetic }
                            or Magic.AllKineticAndManaCost
                            || (spell.Cost is Magic.ManaCost && producesKinetic)
                        : spell.School == Magic.SpellSchool.Electric ? spell.Cost is Magic.ManaCost
                        : spell.School == Magic.SpellSchool.Flow
                            ? spell.Cost is Magic.ManaCost or Magic.WaterAndManaCost && spell.CasterThermal == 0
                        : spell.Cost is Magic.ManaCost or Magic.ThermalAndManaCost,
                    $"Spell '{ability.Id}' of '{placement.Id}' must cost mana, and kinetic for the Kinetic school " +
                    "unless it produces kinetic; Electric spells cost only mana; Flow spells mana or water and mana, " +
                    "with no thermal consequence.");
                Require(
                    !spell.SecondTarget || (spell.Area is null && !ability.IsReaction
                        && ability.TargetRule is not (Abilities.TargetRule.Cell or Abilities.TargetRule.Self)),
                    $"Two-target spell '{ability.Id}' of '{placement.Id}' must target units, without an area.");
                Require(
                    spell.JumpRange >= 0 && (spell.JumpRange == 0 || spell.Conductor is not null),
                    $"Spell '{ability.Id}' of '{placement.Id}' jumps, so it needs a conductor condition.");
                Require(
                    spell.Cost is not Magic.ThermalAndManaCost || spell.CasterThermal == 0,
                    $"Spell '{ability.Id}' of '{placement.Id}' pays thermal, so it can't also change the caster's thermal.");
                Require(
                    spell.Area is null || (ability.TargetRule == Abilities.TargetRule.Cell && !ability.IsReaction),
                    $"Area spell '{ability.Id}' of '{placement.Id}' must target a cell and not be a reaction.");
                var reactionEffects = spell.Effects.Count(e => e is Magic.ReactionEffect);
                Require(
                    ability.IsReaction ? reactionEffects == 1 && spell.Effects.Count == 1 : reactionEffects == 0,
                    $"Spell '{ability.Id}' of '{placement.Id}': a reaction spell has exactly one reaction effect and " +
                    "nothing else; other spells have none.");
            }
        }
    }

    /// <summary>spec §3.12: unique ids, valid quantities, equipment that exists and fits, free left hand under two-handed weapons.</summary>
    private static void ValidateItems(UnitPlacement placement)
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
                    ammo.OnHit.All(e => e is Magic.ThermalEffect),
                    $"Ammunition '{ammo.Id}' of '{id}' has an unsupported on-hit effect (only thermal for now).");
            }

            if (stack.Item is ConsumableDefinition consumable)
            {
                Require(consumable.Effects.Count > 0, $"Consumable '{consumable.Id}' of '{id}' has no effect.");
                Require(
                    consumable.Effects.All(e => e is RestoreManaEffect { Mana.Min: > 0 } or HealEffect { Amount.Min: > 0 }),
                    $"Consumable '{consumable.Id}' of '{id}' has an unsupported effect (mana or healing dice, at least 1).");
                Require(
                    consumable.Cost is { Actions: >= 0, MovePoints: >= 0, BonusActions: >= 0 },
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
