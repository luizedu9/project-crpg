using System.Globalization;
using System.Text.Json.Nodes;

namespace Crpg.Core.Saving.Migrations;

/// <summary>
/// Save format 1 → 2 (PROJECT_SPEC §4.11): the campaign moves under <c>data</c> with a <c>meta</c> header, maps are named
/// by id instead of resource path, and the save time becomes UTC.
/// </summary>
internal static class FormatOneToTwo
{
    /// <summary>The format 2 form of the format 1 save <paramref name="v1"/>.</summary>
    internal static JsonObject Upgrade(JsonObject v1)
    {
        var maps = new JsonArray();
        foreach (var node in v1["maps"] as JsonArray ?? throw Missing("maps"))
        {
            var map = node as JsonObject ?? throw Missing("maps");
            maps.Add(new JsonObject
            {
                ["mapId"] = MapId(Text(map, "path")),
                ["state"] = map["state"]?.DeepClone() ?? throw Missing("state"),
                ["reactionsOff"] = map["reactionsOff"]?.DeepClone() ?? new JsonArray(),
            });
        }

        var mapId = MapId(Text(v1, "encounterPath"));
        return new JsonObject
        {
            ["format"] = 2,
            ["gameVersion"] = "",
            ["meta"] = new JsonObject
            {
                ["savedAt"] = SavedAt(Text(v1, "savedAt")),
                ["playtimeSeconds"] = 0,
                ["mapId"] = mapId,
                ["mapName"] = Text(v1, "mapName"),
                ["partyLevel"] = 0,
                ["heroes"] = new JsonArray(),
            },
            ["data"] = new JsonObject
            {
                ["startedAt"] = MapId(Text(v1, "startedAt")),
                ["mapId"] = mapId,
                ["completed"] = v1["completed"]?.GetValue<bool>() ?? false,
                ["maps"] = maps,
            },
        };
    }

    /// <summary>
    /// The id of the map at <paramref name="path"/>: format 1 named maps by resource path, and every map it knew has its
    /// file name as its id.
    /// </summary>
    internal static string MapId(string path) => Path.GetFileNameWithoutExtension(path);

    /// <summary>Format 1's local <c>yyyy-MM-dd HH:mm</c> as a UTC time (the Unix epoch when unreadable).</summary>
    private static string SavedAt(string local) =>
        DateTime.TryParseExact(local, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal,
            out var time)
            ? new DateTimeOffset(time).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)
            : DateTimeOffset.UnixEpoch.ToString("O", CultureInfo.InvariantCulture);

    private static string Text(JsonObject json, string name) =>
        json[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : throw Missing(name);

    private static InvalidDataException Missing(string name) => new($"The format 1 save has no valid '{name}'.");
}
