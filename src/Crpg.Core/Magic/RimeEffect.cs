namespace Crpg.Core.Magic;

/// <summary>
/// Rime (Rulebook §13), on an area: its wet cells become ice first (<c>Water.Freeze</c>), and the caster gains
/// <paramref name="HeatPerCell"/> Heat per cell frozen, at most <paramref name="MaxHeat"/> (no roll); then every unit in
/// the area is resolved (the spell's chilling effect — twice on a Wet unit).
/// </summary>
public sealed record RimeEffect(int HeatPerCell = 1, int MaxHeat = 6) : SpellEffect;
