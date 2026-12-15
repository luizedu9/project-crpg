using System.Text.Json.Nodes;

namespace Crpg.Core.Saving.Migrations;

/// <summary>
/// Upgrades a save of an older format to <see cref="SaveFile.CurrentFormat"/> (PROJECT_SPEC §4.11), one step per format,
/// on the raw JSON so the old record types never have to be kept. A save from a newer game is refused.
/// </summary>
public static class SaveMigrations
{
    private static readonly Dictionary<int, Func<JsonObject, JsonObject>> Steps = new()
    {
        [1] = FormatOneToTwo.Upgrade,
    };

    /// <summary>The formats a step upgrades from (each to the next one).</summary>
    public static IReadOnlyCollection<int> StepsFrom => Steps.Keys;

    /// <summary>
    /// The format of the save in <paramref name="root"/> (<c>format</c>; format 1 called it <c>version</c>). Throws
    /// <see cref="InvalidDataException"/> when it has none.
    /// </summary>
    public static int FormatOf(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        return (root["format"] ?? root["version"]) is JsonValue value && value.TryGetValue<int>(out var format)
            ? format
            : throw new InvalidDataException("The save has no format number.");
    }

    /// <summary>
    /// <paramref name="root"/> upgraded to <see cref="SaveFile.CurrentFormat"/>. Throws <see cref="NotSupportedException"/>
    /// for a newer format and <see cref="InvalidDataException"/> when a step is missing or the data is damaged.
    /// </summary>
    public static JsonObject Upgrade(JsonObject root)
    {
        var format = FormatOf(root);
        if (format > SaveFile.CurrentFormat)
        {
            throw new NotSupportedException(
                $"The save is from a newer version of the game (format {format}; this one reads up to {SaveFile.CurrentFormat}).");
        }

        while (format < SaveFile.CurrentFormat)
        {
            var step = Steps.GetValueOrDefault(format)
                ?? throw new InvalidDataException($"No upgrade from save format {format}.");
            root = step(root);
            format = FormatOf(root) == format + 1
                ? format + 1
                : throw new InvalidOperationException($"The step from save format {format} wrote another format.");
        }

        return root;
    }
}
