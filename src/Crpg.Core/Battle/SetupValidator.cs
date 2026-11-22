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
            ValidateDefinition(placement, setup.Rules ?? Abilities.RulesConfig.Default);
        }

        var factions = setup.Units.Select(u => u.Faction).Distinct().Count();
        Require(factions >= 2, "A battle needs units from at least two factions.");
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
        Require(
            definition.Weapons.Select(w => w.Id).Distinct().Count() == definition.Weapons.Count,
            $"Unit '{placement.Id}' carries two weapons with the same id.");
        Require(
            definition.StartingWeaponId is null || definition.StartingWeapon is not null,
            $"Unit '{placement.Id}' starts with weapon '{definition.StartingWeaponId}' it does not carry.");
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
                ability.IsSpell == ability.Spell is not null,
                $"Ability '{ability.Id}' of '{placement.Id}' must have spell data exactly when its kind is Spell.");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new ArgumentException(message, "setup");
        }
    }
}
