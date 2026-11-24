using Crpg.Core.Grid;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Steam rose on <paramref name="Added"/> (fire on water) or cleared from <paramref name="Removed"/> (round end, Gust);
/// steam blocks sight, not movement (MAGIC_SPEC §7.29). Cells row by row.
/// </summary>
public sealed record SteamChanged(IReadOnlyList<GridPos> Added, IReadOnlyList<GridPos> Removed) : IBattleEvent;
