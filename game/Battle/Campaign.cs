using Crpg.Core.Battle;
using Crpg.Core.Saving;
using Crpg.Core.Units;

namespace Crpg.Game.Battle;

/// <summary>
/// The running campaign (Rulebook §18), kept across the battle scene's reloads: which map is on, the party travelling
/// between maps, and every map visited — its engine as it was left, so the dead stay dead and the drops, ground and
/// stock stay as they were. <see cref="Save"/> and <see cref="Load"/> turn it into a <see cref="CampaignSave"/> and back
/// (PROJECT_SPEC §4.11): a loaded map is rebuilt from its saved state the first time it is shown again.
/// </summary>
public static class Campaign
{
    /// <summary>The campaign's first map.</summary>
    public const string StartPath = "res://content/campaign/forest_road.tres";

    /// <summary>The campaign's maps in order (the menu lists them as Part 1, Part 2, …; each can start a campaign).</summary>
    public static readonly IReadOnlyList<string> Parts =
    [
        StartPath,
        "res://content/campaign/ruined_village.tres",
        "res://content/campaign/chapel_crypt.tres",
    ];

    private static readonly Dictionary<string, CampaignMap> Maps = [];
    private static readonly Dictionary<string, SavedMap> Loaded = [];

    /// <summary>True from <see cref="Begin"/> until <see cref="End"/>.</summary>
    public static bool Active { get; private set; }

    /// <summary>The map the campaign began at (Restart begins there again).</summary>
    public static string StartedAt { get; private set; } = StartPath;

    /// <summary>The map to load (<c>res://…tres</c>).</summary>
    public static string EncounterPath { get; private set; } = StartPath;

    /// <summary>The entry the party arrives on; null = the map's own hero spawns (the campaign's start).</summary>
    public static string? Entry { get; private set; }

    /// <summary>The heroes travelling from the last map, as they were; null at the start.</summary>
    public static IReadOnlyList<Unit>? Party { get; private set; }

    /// <summary>The boss's lair was cleared (the completion notice was shown once).</summary>
    public static bool Completed { get; set; }

    /// <summary>Starts a new campaign at <paramref name="startPath"/>, forgetting any earlier one.</summary>
    public static void Begin(string startPath = StartPath)
    {
        Maps.Clear();
        Loaded.Clear();
        Active = true;
        StartedAt = startPath;
        EncounterPath = startPath;
        Entry = null;
        Party = null;
        Completed = false;
    }

    /// <summary>Leaves the campaign (back to the menu): everything is forgotten.</summary>
    public static void End()
    {
        Maps.Clear();
        Loaded.Clear();
        Active = false;
        Entry = null;
        Party = null;
        Completed = false;
    }

    /// <summary>The map at <paramref name="path"/> as it was left; null when never visited.</summary>
    public static CampaignMap? Visited(string path) => Maps.GetValueOrDefault(path);

    /// <summary>Keeps <paramref name="map"/> as the state of <paramref name="path"/>.</summary>
    public static void Remember(string path, CampaignMap map)
    {
        Maps[path] = map;
        Loaded.Remove(path);
    }

    /// <summary>The saved state of <paramref name="path"/> from a loaded game, not rebuilt yet; null otherwise.</summary>
    public static SavedMap? SavedState(string path) => Loaded.GetValueOrDefault(path);

    /// <summary>
    /// The running campaign as a save, the current map named <paramref name="mapName"/>. Throws while a command on a
    /// visited map waits on a reaction.
    /// </summary>
    public static CampaignSave Save(string mapName)
    {
        var maps = Loaded.Values
            .Concat(Maps.Select(m => new SavedMap(m.Key, m.Value.Engine.Capture(), m.Value.Toggles.Off)))
            .OrderBy(m => m.Path, StringComparer.Ordinal)
            .ToList();
        return new CampaignSave(CampaignSave.CurrentVersion, DateTime.Now.ToString("yyyy-MM-dd HH:mm"), mapName,
            StartedAt, EncounterPath, Completed, maps);
    }

    /// <summary>
    /// Replaces the running campaign with <paramref name="save"/>: its current map loads next (resumed, no arrival) and
    /// every map is rebuilt from its saved state when shown.
    /// </summary>
    public static void Load(CampaignSave save)
    {
        ArgumentNullException.ThrowIfNull(save);
        if (save.Maps.All(m => m.Path != save.EncounterPath))
        {
            throw new InvalidDataException("The save holds no state for its current map.");
        }

        End();
        Active = true;
        StartedAt = save.StartedAt;
        EncounterPath = save.EncounterPath;
        Completed = save.Completed;
        foreach (var map in save.Maps)
        {
            Loaded[map.Path] = map;
        }
    }

    /// <summary>The party leaves for <paramref name="target"/>, arriving on its <paramref name="entry"/>.</summary>
    public static void Travel(IReadOnlyList<Unit> party, string target, string entry)
    {
        Party = party;
        EncounterPath = target;
        Entry = entry;
    }
}

/// <summary>A visited campaign map: its engine and the reaction switches its policy reads.</summary>
public sealed record CampaignMap(BattleEngine Engine, ReactionToggles Toggles);
