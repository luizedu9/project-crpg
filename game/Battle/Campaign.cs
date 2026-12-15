using Crpg.Core.Battle;
using Crpg.Core.Saving;
using Crpg.Core.Units;
using Crpg.Game.Data;

namespace Crpg.Game.Battle;

/// <summary>
/// The running campaign (Rulebook §18), kept across the battle scene's reloads: which map is on, the party travelling
/// between maps, and every map visited — its engine as it was left, so the dead stay dead and the drops, ground and
/// stock stay as they were. <see cref="Save"/> and <see cref="Load"/> turn it into a <see cref="CampaignSave"/> and back
/// (PROJECT_SPEC §4.11): a loaded map is rebuilt from its saved state the first time it is shown again. It also keeps
/// the play time, whether entering the map still owes an autosave, and notices for the player about a loaded save.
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
    private static readonly List<string> Notices = [];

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

    /// <summary>Seconds played in this campaign (kept in saves).</summary>
    public static double Playtime { get; private set; }

    /// <summary>
    /// The party entered a map (the campaign's start or a travel) and its autosave is not written yet (PROJECT_SPEC §4.11);
    /// a loaded game owes none.
    /// </summary>
    public static bool AutosavePending { get; private set; }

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
        Playtime = 0;
        AutosavePending = true;
        Notices.Clear();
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
        Playtime = 0;
        AutosavePending = false;
        Notices.Clear();
    }

    /// <summary>Adds <paramref name="seconds"/> of play.</summary>
    public static void AddPlaytime(double seconds) => Playtime += seconds;

    /// <summary>The entered map's autosave was written (or given up on).</summary>
    public static void AutosaveDone() => AutosavePending = false;

    /// <summary>Adds a notice for the player, shown when the next map opens.</summary>
    public static void Notify(string notice) => Notices.Add(notice);

    /// <summary>The notices not shown yet, emptied.</summary>
    public static IReadOnlyList<string> TakeNotices()
    {
        var notices = Notices.ToList();
        Notices.Clear();
        return notices;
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
    /// The running campaign as a save written by <paramref name="gameVersion"/>, the current map named
    /// <paramref name="mapName"/>; maps are named by id (<see cref="SaveContent"/>). Throws while a command on a visited
    /// map waits on a reaction.
    /// </summary>
    public static SaveFile Save(string mapName, string gameVersion)
    {
        var maps = Loaded.Values
            .Concat(Maps.Select(m => new SavedMap(SaveContent.MapId(m.Key), m.Value.Engine.Capture(), m.Value.Toggles.Off)))
            .OrderBy(m => m.MapId, StringComparer.Ordinal)
            .ToList();
        var heroes = Maps.TryGetValue(EncounterPath, out var current)
            ? current.Engine.State.Units.Where(u => u.IsHero).ToList()
            : [];
        var mapId = SaveContent.MapId(EncounterPath);
        var meta = new SaveMeta(DateTimeOffset.UtcNow, Playtime, mapId, mapName,
            heroes.Count == 0 ? 0 : heroes.Max(h => h.Level), heroes.Select(h => h.Definition.Name).ToList());
        return new SaveFile(SaveFile.CurrentFormat, gameVersion, meta,
            new CampaignSave(SaveContent.MapId(StartedAt), mapId, Completed, maps));
    }

    /// <summary>
    /// Replaces the running campaign with <paramref name="save"/>: its current map loads next (resumed, no arrival, no
    /// autosave) and every map is rebuilt from its saved state when shown. Maps are found by id through the aliases; a
    /// map the content no longer has is dropped with a notice, unless it is the current one (then
    /// <see cref="InvalidDataException"/>).
    /// </summary>
    public static void Load(SaveFile save)
    {
        ArgumentNullException.ThrowIfNull(save);
        var data = save.Data;
        var current = SaveContent.MapPath(data.MapId)
            ?? throw new InvalidDataException($"The save's map '{data.MapId}' no longer exists.");
        var notices = new List<string>();
        var maps = new Dictionary<string, SavedMap>();
        foreach (var map in data.Maps)
        {
            if (SaveContent.MapPath(map.MapId) is { } path)
            {
                maps[path] = map with { MapId = SaveContent.MapId(path) };
            }
            else
            {
                notices.Add($"The map '{map.MapId}' no longer exists; its saved state was dropped.");
            }
        }

        if (!maps.ContainsKey(current))
        {
            throw new InvalidDataException("The save holds no state for its current map.");
        }

        var startedAt = SaveContent.MapPath(data.StartedAt);
        if (startedAt is null)
        {
            notices.Add($"The campaign's first map '{data.StartedAt}' no longer exists; Restart begins at Part 1.");
        }

        End();
        Active = true;
        StartedAt = startedAt ?? StartPath;
        EncounterPath = current;
        Completed = data.Completed;
        Playtime = save.Meta.PlaytimeSeconds;
        foreach (var (path, map) in maps)
        {
            Loaded[path] = map;
        }

        Notices.AddRange(notices);
    }

    /// <summary>The party leaves for <paramref name="target"/>, arriving on its <paramref name="entry"/>.</summary>
    public static void Travel(IReadOnlyList<Unit> party, string target, string entry)
    {
        Party = party;
        EncounterPath = target;
        Entry = entry;
        AutosavePending = true;
    }
}

/// <summary>A visited campaign map: its engine and the reaction switches its policy reads.</summary>
public sealed record CampaignMap(BattleEngine Engine, ReactionToggles Toggles);
