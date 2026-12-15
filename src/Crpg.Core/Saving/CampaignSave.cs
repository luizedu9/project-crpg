namespace Crpg.Core.Saving;

/// <summary>
/// A saved campaign (PROJECT_SPEC §4.11): which map is on, where the campaign began, and every visited map's state.
/// Maps are named by their stable id, never by file path.
/// </summary>
/// <param name="StartedAt">The id of the map the campaign began at (Restart begins there).</param>
/// <param name="MapId">The current map's id.</param>
/// <param name="Completed">The completion notice was already shown.</param>
/// <param name="Maps">Every visited map; the current one is among them.</param>
public sealed record CampaignSave(string StartedAt, string MapId, bool Completed, IReadOnlyList<SavedMap> Maps);

/// <summary>One visited map: its id, its engine's state and the reactions switched off there (unit id, key).</summary>
public sealed record SavedMap(string MapId, BattleSnapshot State, IReadOnlyList<string[]> ReactionsOff);
