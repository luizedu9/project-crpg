using System.Text.Json;
using System.Text.Json.Nodes;
using Crpg.Core.Saving.Migrations;

namespace Crpg.Core.Saving;

/// <summary>
/// One save file (PROJECT_SPEC §4.11): its format, the game version that wrote it, a header for the slot list and the
/// campaign itself. Older formats are upgraded on reading (<see cref="SaveMigrations"/>), never refused.
/// </summary>
/// <param name="Format">The save format (<see cref="CurrentFormat"/> when written by this build).</param>
/// <param name="GameVersion">The game version that wrote it (for bug reports only; reading never depends on it).</param>
/// <param name="Meta">What the slot list shows.</param>
/// <param name="Data">The campaign.</param>
public sealed record SaveFile(int Format, string GameVersion, SaveMeta Meta, CampaignSave Data)
{
    /// <summary>
    /// The format this build writes. Bump it only for a change old saves can't be read through (a rename, a new meaning),
    /// with a step in <see cref="SaveMigrations"/> and a fixture; an added field with a default needs neither.
    /// </summary>
    public const int CurrentFormat = 2;

    /// <summary>
    /// The save in <paramref name="json"/>, upgraded to <see cref="CurrentFormat"/>. Throws
    /// <see cref="InvalidDataException"/> for damaged data and <see cref="NotSupportedException"/> for a save written by
    /// a newer game.
    /// </summary>
    public static SaveFile Parse(string json)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"The saved data is damaged: {ex.Message}", ex);
        }

        var upgraded = SaveMigrations.Upgrade(
            root as JsonObject ?? throw new InvalidDataException("The saved data is empty or not an object."));
        try
        {
            var save = upgraded.Deserialize<SaveFile>(SnapshotJson.Options);
            return save is { Meta: not null, Data.Maps: not null }
                ? save
                : throw new InvalidDataException("The saved data is incomplete.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"The saved data is damaged: {ex.Message}", ex);
        }
    }

    /// <summary>The save as JSON (<see cref="SnapshotJson.Options"/>).</summary>
    public string ToJson() => SnapshotJson.Write(this);
}
