using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Warp Field (Rulebook §11): a gravity zone that belongs to its caster's side (<see cref="BattleState.Warps"/>). Enemy
/// projectiles that cross it get −<see cref="TerrainRules.WarpShot"/>; that side's units standing inside get
/// +<see cref="TerrainRules.WarpShot"/> on their projectiles, which curve: they ignore line of sight.
/// </summary>
public static class Warp
{
    /// <summary>The side whose Warp Field <paramref name="cell"/> is; null when it holds none.</summary>
    public static Faction? Side(IReadOnlyBattleState state, GridPos cell) =>
        state is BattleState battle && battle.Warps.TryGetValue(cell, out var side)
            && state.AreaEffects.Has(cell, AreaEffect.WarpField)
            ? side
            : null;

    /// <summary>
    /// Whether <paramref name="shooter"/>'s <paramref name="ability"/> curves (ignores line of sight): a projectile
    /// shot from a cell of its own side's Warp Field.
    /// </summary>
    public static bool Curves(IReadOnlyBattleState state, Unit shooter, AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(shooter);
        return CurvesFrom(state, shooter, shooter.Position, ability);
    }

    /// <summary>Whether <paramref name="shooter"/>'s <paramref name="ability"/> would curve if shot from <paramref name="cell"/>.</summary>
    public static bool CurvesFrom(IReadOnlyBattleState state, Unit shooter, GridPos cell, AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(shooter);
        ArgumentNullException.ThrowIfNull(ability);
        return ability.IsProjectile && !shooter.IsObject && Side(state, cell) == shooter.Faction;
    }

    /// <summary>
    /// The Warp Fields' bonus to <paramref name="shooter"/>'s roll with <paramref name="ability"/> at
    /// <paramref name="target"/>: + when it <see cref="Curves"/>, − when the line between them (either end included)
    /// touches another side's Warp Field; 0 for anything but a projectile.
    /// </summary>
    public static int ShotBonus(IReadOnlyBattleState state, Unit shooter, GridPos target, AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(shooter);
        ArgumentNullException.ThrowIfNull(ability);
        if (!ability.IsProjectile)
        {
            return 0;
        }

        var shot = state.Rules.Terrain.WarpShot;
        var bonus = Curves(state, shooter, ability) ? shot : 0;
        if (LineOfSight.SupercoverLine(shooter.Position, target)
            .Any(c => Side(state, c) is { } side && side != shooter.Faction))
        {
            bonus -= shot;
        }

        return bonus;
    }
}
