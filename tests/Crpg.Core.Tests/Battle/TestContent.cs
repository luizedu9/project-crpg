using Crpg.Core.Abilities;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.Battle;

/// <summary>Unit and ability content for tests, including the first-encounter roster (spec §3.10).</summary>
public static class TestContent
{
    /// <summary>Melee 1, +5, 1d6+2.</summary>
    public static readonly AbilityDefinition Strike = Melee("strike", 5, "1d6+2");

    /// <summary>Ranged 2–6, +5, 1d6.</summary>
    public static readonly AbilityDefinition Bow = Ranged("bow", 2, 6, 5, "1d6");

    /// <summary>Ranged 1–6, +5, 1d6 (usable when adjacent).</summary>
    public static readonly AbilityDefinition Javelin = Ranged("javelin", 1, 6, 5, "1d6");

    /// <summary>Longsword: Slash (melee 1, +5, 1d8+3).</summary>
    public static readonly WeaponDefinition Longsword = Weapon("longsword", Melee("slash", 5, "1d8+3"));

    /// <summary>Lance: Pierce (melee 1, +5, 1d8+3) or Throw (ranged 1–6, +5, 1d6+3; the lance is lost).</summary>
    public static readonly WeaponDefinition Lance = Weapon("lance",
        Melee("pierce", 5, "1d8+3", DamageType.Piercing),
        Ranged("throw", 1, 6, 5, "1d6+3", DamageType.Piercing) with { ConsumesWeapon = true, VisualId = "lance" });

    /// <summary>Scimitar: Slash (melee 1, +4, 1d6+2).</summary>
    public static readonly WeaponDefinition Scimitar = Weapon("scimitar", Melee("slash", 4, "1d6+2"));

    /// <summary>Fighter: 24 HP, AC 16, Speed 6, Init +1; Longsword in hand, Lance carried.</summary>
    public static readonly UnitDefinition Fighter = MakeUnit("fighter", 24, 16, 1, Longsword, Lance);

    /// <summary>Archer: 16 HP, AC 13, Speed 6, Init +3; Shortbow (Shoot 2–8) and Dagger (Stab).</summary>
    public static readonly UnitDefinition Archer = MakeUnit("archer", 16, 13, 3,
        Weapon("shortbow", Ranged("shoot", 2, 8, 5, "1d6+3", DamageType.Piercing)),
        Weapon("dagger", Melee("stab", 5, "1d4+3", DamageType.Piercing)));

    /// <summary>Goblin: 12 HP, AC 12, Speed 6, Init +2; Scimitar in hand, Lance carried.</summary>
    public static readonly UnitDefinition Goblin = MakeUnit("goblin", 12, 12, 2, Scimitar, Lance);

    /// <summary>Goblin Archer: 8 HP, AC 13, Speed 6, Init +2; the same Shortbow (Shoot) as the Archer.</summary>
    public static readonly UnitDefinition GoblinArcher = MakeUnit("goblin-archer", 8, 13, 2, Archer.Weapons[0]);

    /// <summary>A unit carrying <paramref name="weapons"/> (first in hand) with no innate abilities.</summary>
    public static UnitDefinition Armed(int hp = 10, int ac = 12, params WeaponDefinition[] weapons) =>
        new("armed", "Armed", hp, ac, 6, 0, weapons, []);

    /// <summary>A plain unit with innate <paramref name="abilities"/> (default: Strike and Bow).</summary>
    public static UnitDefinition Dummy(
        int hp = 10, int ac = 12, int speed = 6, int initiative = 0, params AbilityDefinition[] abilities) =>
        new("dummy", "Dummy", hp, ac, speed, initiative, [], abilities.Length > 0 ? abilities : [Strike, Bow]);

    /// <summary>A melee attack ability.</summary>
    public static AbilityDefinition Melee(string id, int bonus, string damage, DamageType type = DamageType.Slashing) =>
        new(new AbilityId(id), id, "", AbilityKind.MeleeAttack, 1, 1, true, TargetRule.Enemy, bonus,
            DiceExpression.Parse(damage), type, AbilityCost.Action, id);

    /// <summary>A ranged attack ability.</summary>
    public static AbilityDefinition Ranged(
        string id, int min, int max, int bonus, string damage, DamageType type = DamageType.Piercing) =>
        new(new AbilityId(id), id, "", AbilityKind.RangedAttack, min, max, true, TargetRule.Enemy, bonus,
            DiceExpression.Parse(damage), type, AbilityCost.Action, "arrow");

    /// <summary>A weapon granting <paramref name="abilities"/>.</summary>
    public static WeaponDefinition Weapon(string id, params AbilityDefinition[] abilities) => new(id, id, abilities);

    private static UnitDefinition MakeUnit(string id, int hp, int ac, int init, params WeaponDefinition[] weapons) =>
        new(id, id, hp, ac, Speed: 6, init, weapons, []);
}
