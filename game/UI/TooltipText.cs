using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Units;

namespace Crpg.Game.UI;

/// <summary>Player-facing text for tooltips and the action bar; the UI's translation of Core values (spec §6.3).</summary>
public static class TooltipText
{
    /// <summary>Unit summary: name, HP and AC.</summary>
    public static string ForUnit(Unit unit) =>
        $"{unit.Definition.Name}\nHP {unit.Hp}/{unit.Definition.MaxHp} · AC {unit.ArmorClass}";

    /// <summary>Path cost against remaining movement, e.g. <c>4 / 6</c>.</summary>
    public static string ForMove(int cost, int remaining) => $"Move {cost} / {remaining}";

    /// <summary>Attack preview on <paramref name="target"/>: hit chance and damage, or why it is not allowed.</summary>
    public static string ForAttack(Unit target, AbilityPreview preview) => preview.IsValid
        ? $"{target.Definition.Name}\nHit {Math.Round(preview.HitChance * 100)}% · {preview.MinDamage}–{preview.MaxDamage} dmg"
        : $"{target.Definition.Name}\n{ForReason(preview.Reason)}";

    /// <summary>Resource summary for the action bar, including the weapon in hand.</summary>
    public static string ForResources(Unit unit) =>
        $"{unit.Definition.Name} ({unit.EquippedWeapon?.Name ?? "unarmed"}) · " +
        $"Move {unit.Resources.MovePoints}/{unit.Definition.Speed} · Action {unit.Resources.Actions}";

    /// <summary>One-line ability summary, e.g. <c>Throw: ranged 1–6, +5, 1d6+3 (thrown)</c>.</summary>
    public static string ForAbility(AbilityDefinition ability)
    {
        var kind = ability.Kind == AbilityKind.MeleeAttack ? "melee" : "ranged";
        var range = ability.MinRange == ability.MaxRange ? $"{ability.MaxRange}" : $"{ability.MinRange}–{ability.MaxRange}";
        var thrown = ability.ConsumesWeapon ? " (thrown, weapon lost)" : "";
        return $"{ability.Name}: {kind} {range}, {Signed(ability.AttackBonus)}, {ability.Damage}{thrown}";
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
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown validation reason."),
    };

    private static string Signed(int value) => value < 0 ? $"{value}" : $"+{value}";
}
