using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Game.Data;

/// <summary>
/// Temporary first-encounter content (spec §3.10) in code until M7 moves units, weapons, abilities and
/// encounters into <c>.tres</c> resources. Placements match <c>content/maps/first_encounter.tscn</c>.
/// </summary>
public static class DemoContent
{
    /// <summary>Fighter, Archer vs. Goblin, Goblin Archer at their starting cells.</summary>
    public static IReadOnlyList<UnitPlacement> FirstEncounterPlacements() =>
    [
        new(new UnitId("fighter"), Fighter, Faction.Player, new GridPos(3, 3)),
        new(new UnitId("archer"), Archer, Faction.Player, new GridPos(2, 6)),
        new(new UnitId("goblin"), Goblin, Faction.Enemy, new GridPos(16, 4)),
        new(new UnitId("goblin-archer"), GoblinArcher, Faction.Enemy, new GridPos(16, 8)),
    ];

    private static UnitDefinition Fighter => Unit("fighter", "Fighter", 24, 16, 1,
        Weapon("longsword", "Longsword", Melee("slash", "Slash", 5, "1d8+3", DamageType.Slashing, "slash")),
        Weapon("javelin", "Javelin", Ranged("throw", "Throw", 1, 6, 5, "1d6+3", "javelin")));

    private static UnitDefinition Archer => Unit("archer", "Archer", 16, 13, 3,
        Weapon("shortbow", "Shortbow", Ranged("shoot", "Shoot", 2, 12, 5, "1d6+3", "arrow")),
        Weapon("dagger", "Dagger", Melee("stab", "Stab", 5, "1d4+3", DamageType.Piercing, "stab")));

    private static UnitDefinition Goblin => Unit("goblin", "Goblin", 12, 12, 2,
        Weapon("scimitar", "Scimitar", Melee("slash", "Slash", 4, "1d6+2", DamageType.Slashing, "slash")));

    private static UnitDefinition GoblinArcher => Unit("goblin-archer", "Goblin Archer", 8, 13, 2,
        Weapon("shortbow", "Shortbow", Ranged("shoot", "Shoot", 2, 10, 4, "1d6+2", "arrow")));

    private static UnitDefinition Unit(string id, string name, int hp, int ac, int init, params WeaponDefinition[] weapons) =>
        new(id, name, hp, ac, Speed: 6, init, weapons, []);

    private static WeaponDefinition Weapon(string id, string name, params AbilityDefinition[] abilities) =>
        new(id, name, abilities);

    private static AbilityDefinition Melee(string id, string name, int bonus, string damage, DamageType type, string visual) =>
        new(new AbilityId(id), name, $"Melee attack, {damage}.", AbilityKind.MeleeAttack, 1, 1, true, TargetRule.Enemy,
            bonus, DiceExpression.Parse(damage), type, AbilityCost.Action, visual);

    private static AbilityDefinition Ranged(string id, string name, int min, int max, int bonus, string damage, string visual) =>
        new(new AbilityId(id), name, $"Ranged attack {min}-{max}, {damage}.", AbilityKind.RangedAttack, min, max, true,
            TargetRule.Enemy, bonus, DiceExpression.Parse(damage), DamageType.Piercing, AbilityCost.Action, visual);
}
