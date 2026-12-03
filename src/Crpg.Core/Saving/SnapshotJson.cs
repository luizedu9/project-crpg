using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crpg.Core.Saving;

/// <summary>
/// The JSON form of saved data (PROJECT_SPEC §4.11): enums by name, camel-case names; the same options for a
/// <see cref="BattleSnapshot"/> and for anything wrapping it.
/// </summary>
public static class SnapshotJson
{
    /// <summary>The serializer options every save uses.</summary>
    public static JsonSerializerOptions Options { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary><paramref name="value"/> as JSON.</summary>
    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);

    /// <summary>The <typeparamref name="T"/> in <paramref name="json"/>; throws <see cref="InvalidDataException"/> on bad data.</summary>
    public static T Read<T>(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, Options)
                ?? throw new InvalidDataException("The saved data is empty.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"The saved data is damaged: {ex.Message}", ex);
        }
    }
}
