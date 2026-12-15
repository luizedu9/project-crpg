using Crpg.Core.Saving;
using Crpg.Game.UI;
using Godot;

namespace Crpg.Game.Battle;

/// <summary>
/// The save slots (PROJECT_SPEC §4.11): the quicksave (F5 / F9), three rotating autosaves and three manual slots, each a
/// <see cref="SaveStore"/> file in <c>user://saves/</c> with an optional <c>&lt;slot&gt;.png</c> thumbnail.
/// </summary>
public static class SaveSlots
{
    /// <summary>The quicksave slot.</summary>
    public const string Quick = "quick";

    private const int ThumbnailWidth = 320;

    /// <summary>The autosave slots, written in turn (an empty one first, else the oldest).</summary>
    public static readonly IReadOnlyList<string> Auto = ["auto1", "auto2", "auto3"];

    /// <summary>The manual slots, in the order the save window lists them.</summary>
    public static readonly IReadOnlyList<string> Manual = ["slot1", "slot2", "slot3"];

    private static SaveStore? _store;

    /// <summary>Every slot: the quicksave, the autosaves, then the manual ones.</summary>
    public static IReadOnlyList<string> All => [Quick, .. Auto, .. Manual];

    /// <summary>The save files (<c>user://saves</c>).</summary>
    public static SaveStore Store => _store ??= new SaveStore(ProjectSettings.GlobalizePath("user://saves"));

    /// <summary>The version saves record: Project Settings → Application → Config → Version, or "dev".</summary>
    public static string GameVersion =>
        ProjectSettings.GetSetting("application/config/version").AsString() is { Length: > 0 } version ? version : "dev";

    /// <summary>The slot's name for the player: Quicksave, Autosave 1, Slot 1, ….</summary>
    public static string Title(string slot) =>
        slot == Quick ? "Quicksave"
        : Auto.Contains(slot) ? $"Autosave {Auto.ToList().IndexOf(slot) + 1}"
        : $"Slot {Manual.ToList().IndexOf(slot) + 1}";

    /// <summary>True when the slot holds a save.</summary>
    public static bool Exists(string slot) => Store.Exists(slot);

    /// <summary>
    /// Writes <paramref name="save"/> to <paramref name="slot"/> (the previous save stays as its backup) with
    /// <paramref name="thumbnail"/>, or no picture when null.
    /// </summary>
    public static void Write(string slot, SaveFile save, Image? thumbnail)
    {
        Store.Write(slot, save);
        var png = ThumbnailPath(slot);
        if (thumbnail is null)
        {
            File.Delete(png); // never show an older save's picture
        }
        else if (thumbnail.SavePng(png) != Error.Ok)
        {
            GD.PushWarning($"Could not write the thumbnail {png}.");
        }
    }

    /// <summary>The autosave slot to write next: an empty one, else the one saved longest ago (a damaged one first).</summary>
    public static string NextAuto() =>
        Auto.FirstOrDefault(slot => !Exists(slot)) ?? Auto.MinBy(slot => Peek(slot)?.Meta.SavedAt ?? DateTimeOffset.MinValue)!;

    /// <summary>A viewport picture scaled down for a slot thumbnail.</summary>
    public static Image Thumbnail(Image frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var height = Math.Max(1, ThumbnailWidth * frame.GetHeight() / Math.Max(1, frame.GetWidth()));
        frame.Resize(ThumbnailWidth, height, Image.Interpolation.Bilinear);
        return frame;
    }

    /// <summary>
    /// Makes the save in <paramref name="slot"/> the running campaign (<see cref="Campaign.Load"/>); the caller then opens
    /// the battle scene. Returns why it failed, or null.
    /// </summary>
    public static string? LoadCampaign(string slot)
    {
        try
        {
            if (Store.Read(slot) is not { } read)
            {
                return $"{Title(slot)} is empty.";
            }

            Campaign.Load(read.Save);
            if (read.FromBackup)
            {
                Campaign.Notify($"{Title(slot)} was damaged; the save before it was loaded instead.");
            }

            GD.Print($"Loaded {Title(slot)}: {read.Save.Meta.MapName}, format {read.Save.Format}"
                + (read.FromBackup ? " (from its backup)." : "."));
            return null;
        }
        catch (Exception ex) when (ex is InvalidDataException or NotSupportedException or IOException)
        {
            GD.PushError($"Loading {Title(slot)} failed: {ex}");
            return $"This save can't be loaded: {ex.Message}";
        }
    }

    /// <summary>
    /// The save window's rows: saving lists the manual slots; loading the quicksave and autosaves too, with empty ones
    /// disabled.
    /// </summary>
    public static IReadOnlyList<SlotRow> Rows(bool saving) =>
        (saving ? Manual : All).Select(slot =>
        {
            var exists = Exists(slot);
            return new SlotRow(
                slot, Title(slot), exists ? Describe(slot) : "Empty", saving || exists, exists ? LoadThumbnail(slot) : null);
        }).ToList();

    /// <summary>What the slot list shows: "map · Level n · h:mm played · time", "Empty", or why it can't be read.</summary>
    public static string Describe(string slot)
    {
        try
        {
            if (Store.Read(slot) is not { Save.Meta: var meta })
            {
                return "Empty";
            }

            var parts = new List<string> { meta.MapName };
            if (meta.PartyLevel > 0)
            {
                parts.Add($"Level {meta.PartyLevel}");
            }

            if (meta.PlaytimeSeconds >= 60)
            {
                var played = TimeSpan.FromSeconds(meta.PlaytimeSeconds);
                parts.Add($"{(int)played.TotalHours}:{played.Minutes:00} played");
            }

            parts.Add(meta.SavedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
            return string.Join(" · ", parts);
        }
        catch (NotSupportedException)
        {
            return "From a newer version";
        }
        catch (InvalidDataException)
        {
            return "Damaged save";
        }
    }

    private static SaveFile? Peek(string slot)
    {
        try
        {
            return Store.Read(slot)?.Save;
        }
        catch (Exception ex) when (ex is InvalidDataException or NotSupportedException)
        {
            return null;
        }
    }

    private static Texture2D? LoadThumbnail(string slot)
    {
        var png = ThumbnailPath(slot);
        return File.Exists(png) && Image.LoadFromFile(png) is { } image ? ImageTexture.CreateFromImage(image) : null;
    }

    private static string ThumbnailPath(string slot) => Path.ChangeExtension(Store.PathOf(slot), ".png");
}
