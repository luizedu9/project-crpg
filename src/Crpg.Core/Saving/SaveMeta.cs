namespace Crpg.Core.Saving;

/// <summary>
/// A save's header (PROJECT_SPEC §4.11): what the slot list shows without rebuilding anything.
/// </summary>
/// <param name="SavedAt">When it was saved (UTC).</param>
/// <param name="PlaytimeSeconds">The campaign's play time so far.</param>
/// <param name="MapId">The current map's id.</param>
/// <param name="MapName">The current map's name.</param>
/// <param name="PartyLevel">The party's highest level; 0 when unknown (a save upgraded from format 1).</param>
/// <param name="Heroes">The heroes' names; empty when unknown.</param>
public sealed record SaveMeta(
    DateTimeOffset SavedAt,
    double PlaytimeSeconds,
    string MapId,
    string MapName,
    int PartyLevel,
    IReadOnlyList<string> Heroes);
