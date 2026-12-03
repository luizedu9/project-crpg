using Crpg.Core.Saving;
using Crpg.Game.UI;
using Godot;
using FileAccess = Godot.FileAccess;

namespace Crpg.Game.Battle;

/// <summary>
/// The save files (PROJECT_SPEC §4.11): the quicksave (F5 / F9) and three manual slots, as JSON in
/// <c>user://saves/</c>.
/// </summary>
public static class SaveSlots
{
    /// <summary>The quicksave slot.</summary>
    public const string Quick = "quick";

    private const string Folder = "user://saves";

    /// <summary>The manual slots, in the order the save window lists them.</summary>
    public static readonly IReadOnlyList<string> Manual = ["slot1", "slot2", "slot3"];

    /// <summary>Every slot: the quicksave, then the manual ones.</summary>
    public static IReadOnlyList<string> All => [Quick, .. Manual];

    /// <summary>The slot's name for the player: Quicksave, Slot 1, ….</summary>
    public static string Title(string slot) =>
        slot == Quick ? "Quicksave" : $"Slot {Manual.ToList().IndexOf(slot) + 1}";

    /// <summary>True when the slot holds a file.</summary>
    public static bool Exists(string slot) => FileAccess.FileExists(PathOf(slot));

    /// <summary>Writes <paramref name="save"/> to <paramref name="slot"/>, replacing what was there.</summary>
    public static void Write(string slot, CampaignSave save)
    {
        DirAccess.MakeDirRecursiveAbsolute(Folder);
        using var file = FileAccess.Open(PathOf(slot), FileAccess.ModeFlags.Write)
            ?? throw new IOException($"Could not write {PathOf(slot)}: {FileAccess.GetOpenError()}.");
        file.StoreString(SnapshotJson.Write(save));
    }

    /// <summary>
    /// The save in <paramref name="slot"/>; null when empty. Throws <see cref="InvalidDataException"/> for a damaged file
    /// or another save format.
    /// </summary>
    public static CampaignSave? Read(string slot)
    {
        if (!Exists(slot))
        {
            return null;
        }

        var save = SnapshotJson.Read<CampaignSave>(FileAccess.GetFileAsString(PathOf(slot)));
        return save.Version == CampaignSave.CurrentVersion
            ? save
            : throw new InvalidDataException($"The save is from another version of the game ({save.Version}).");
    }

    /// <summary>
    /// Makes the save in <paramref name="slot"/> the running campaign (<see cref="Campaign.Load"/>); the caller then opens
    /// the battle scene. Returns why it failed, or null.
    /// </summary>
    public static string? LoadCampaign(string slot)
    {
        try
        {
            if (Read(slot) is not { } save)
            {
                return $"{Title(slot)} is empty.";
            }

            Campaign.Load(save);
            GD.Print($"Loaded {Title(slot)}: {save.MapName}, saved {save.SavedAt}.");
            return null;
        }
        catch (InvalidDataException ex)
        {
            GD.PushError($"Loading {Title(slot)} failed: {ex}");
            return $"This save can't be loaded: {ex.Message}";
        }
    }

    /// <summary>
    /// The save window's rows: saving lists the manual slots; loading the quicksave too, with empty ones disabled.
    /// </summary>
    public static IReadOnlyList<SlotRow> Rows(bool saving) =>
        (saving ? Manual : All).Select(slot =>
        {
            var exists = Exists(slot);
            return new SlotRow(slot, Title(slot), exists ? Describe(slot) : "Empty", saving || exists);
        }).ToList();

    /// <summary>What the slot list shows: "map — time", "Empty", or "Damaged save".</summary>
    public static string Describe(string slot)
    {
        try
        {
            return Read(slot) is { } save ? $"{save.MapName} — {save.SavedAt}" : "Empty";
        }
        catch (InvalidDataException)
        {
            return "Damaged save";
        }
    }

    private static string PathOf(string slot) => $"{Folder}/{slot}.json";
}
