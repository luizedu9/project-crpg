using Crpg.Core.Saving;

namespace Crpg.Game.Battle;

/// <summary>
/// A saved campaign (PROJECT_SPEC §4.11): which map is on, where the campaign began, and every visited map's state.
/// Written as JSON by <see cref="SaveSlots"/>.
/// </summary>
/// <param name="Version">The save format (<see cref="CurrentVersion"/>); other versions are refused.</param>
/// <param name="SavedAt">Local time of saving, <c>yyyy-MM-dd HH:mm</c>.</param>
/// <param name="MapName">The current map's name (shown in the slot list).</param>
/// <param name="StartedAt">The part the campaign began at (Restart begins there).</param>
/// <param name="EncounterPath">The current map.</param>
/// <param name="Completed">The completion notice was already shown.</param>
/// <param name="Maps">Every visited map; the current one is among them.</param>
public sealed record CampaignSave(
    int Version,
    string SavedAt,
    string MapName,
    string StartedAt,
    string EncounterPath,
    bool Completed,
    IReadOnlyList<SavedMap> Maps)
{
    /// <summary>The save format this build writes and reads.</summary>
    public const int CurrentVersion = 1;
}

/// <summary>One visited map: its engine's state and the reactions switched off there (unit id, key).</summary>
public sealed record SavedMap(string Path, BattleSnapshot State, IReadOnlyList<string[]> ReactionsOff);
