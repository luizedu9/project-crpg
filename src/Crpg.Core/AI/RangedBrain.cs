using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// Ranged brain (PROJECT_SPEC §4.8, Rulebook §8) around its preferred (reusable) ranged weapon:
/// 0. a unit that knows spells (the Emberwarden, the Arcwright) casts instead when its best cast is worth more per token
///    than its best shot (<see cref="AiScoring.BestCast"/> vs <see cref="AiScoring.BestAttack"/>; ties shoot), or when it
///    has no shot;
/// 1. shoot if a target is in range with LOS (equipping the ranged weapon first if needed);
/// 2. if an enemy is adjacent and a melee weapon is carried, equip it and strike;
/// 3. otherwise, with the ranged weapon in hand, move to the reachable cell that gives range + LOS, preferring
///    (1) least movement, (2) farthest from enemies; if none this turn, approach the cheapest such cell.
/// No retreat after shooting. Units without any ranged weapon fall back to <see cref="MeleeBrain"/>.
/// </summary>
public sealed class RangedBrain : IAiBrain
{
    private static readonly MeleeBrain Fallback = new();

    /// <inheritdoc />
    public ICommand ChooseNext(AiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var self = context.Self;
        if (self.Resources.Tokens < 1)
        {
            return new EndTurnCommand(self.Id);
        }

        var weapon = AiTactics.PreferredWeapon(self, Delivery.Ranged);
        var ranged = AiTactics.AbilitiesWith(self, weapon, Delivery.Ranged).Where(a => !a.ConsumesWeapon).ToList();
        var shot = ranged.Count > 0
            ? AiScoring.BestAttack(context, self, a => a.IsAttack && a.Delivery == Delivery.Ranged && !a.ConsumesWeapon)
            : null;
        var cast = AiScoring.BestCast(context, self, AiScoring.AffordableSpells(context.State, self));
        if (cast is { } spell && (shot is not { } best || spell.PerToken > best.PerToken))
        {
            return spell.Command; // a valid cast now beats no shot, or a weaker one (per token)
        }

        if (ranged.Count == 0)
        {
            return Fallback.ChooseNext(context);
        }

        if (shot is { } fire)
        {
            return fire.Command;
        }

        if (AiTactics.CanAttackFrom(context, self, ranged, self.Position)
            && AiTactics.EquipIfNeeded(context, self, weapon) is { } equipRanged)
        {
            return equipRanged;
        }

        return BackupMelee(context, self)
            ?? AiTactics.EquipIfNeeded(context, self, weapon)
            ?? AiTactics.MoveToFire(context, self, ranged)
            ?? new EndTurnCommand(self.Id);
    }

    private static ICommand? BackupMelee(AiContext context, Unit self)
    {
        // a shooter never punches (the unarmed Strike, Rulebook §8.1): it steps away and shoots, or draws a melee weapon
        var unarmed = context.State.Rules.UnarmedStrike.Id;
        var strike = AiTactics.BestAttack(
            context, self, a => a.IsAttack && a.Delivery == Delivery.Melee && a.Id != unarmed);
        if (strike is not null)
        {
            return strike;
        }

        var melee = AiTactics.PreferredWeapon(self, Delivery.Melee);
        var abilities = AiTactics.AbilitiesWith(self, melee, Delivery.Melee);
        return AiTactics.CanAttackFrom(context, self, abilities, self.Position)
            ? AiTactics.EquipIfNeeded(context, self, melee)
            : null;
    }

}
