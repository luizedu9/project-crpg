namespace Crpg.Core.Magic;

/// <summary>
/// Wind (Rulebook §13), a cell spell aimed at an adjacent cell (its direction): every cloud (steam, Toxic Cloud) within
/// <paramref name="Reach"/> of the caster moves up to <paramref name="Cells"/> cells that way, or disperses when the
/// caster picked one of its cells (<see cref="ICellChoice"/>, <see cref="CellChoices"/>); burning cells within
/// <paramref name="Reach"/> last <paramref name="BurningRounds"/> more round ends (<c>Weather.Blow</c>). No roll.
/// </summary>
public sealed record WindEffect(int Reach = 6, int Cells = 4, int BurningRounds = 1) : SpellEffect, ICellChoice
{
    /// <summary>Any number of cloud cells (one is enough to disperse its cloud).</summary>
    public int MaxCells => 99;
}
