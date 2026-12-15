using System.Runtime.ExceptionServices;
using System.Text;

namespace Crpg.Core.Saving;

/// <summary>
/// Save files in one folder (PROJECT_SPEC §4.11), one per slot: <c>&lt;slot&gt;.json</c>. A write goes to
/// <c>.json.tmp</c> first and then replaces the file in one step, keeping the previous one as <c>.json.bak</c>, so a crash
/// never leaves a slot without a whole save; a damaged file is read from its backup instead.
/// </summary>
public sealed class SaveStore
{
    /// <summary>A store over <paramref name="folder"/> (created on the first write).</summary>
    public SaveStore(string folder)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        Folder = folder;
    }

    /// <summary>The folder holding the files.</summary>
    public string Folder { get; }

    /// <summary>The file of <paramref name="slot"/>.</summary>
    public string PathOf(string slot) => Path.Combine(Folder, $"{slot}.json");

    /// <summary>The previous save of <paramref name="slot"/>, kept by the last write.</summary>
    public string BackupOf(string slot) => PathOf(slot) + ".bak";

    /// <summary>True when the slot holds a save (or only its backup).</summary>
    public bool Exists(string slot) => File.Exists(PathOf(slot)) || File.Exists(BackupOf(slot));

    /// <summary>Writes <paramref name="save"/> to <paramref name="slot"/>; the save it replaces becomes the backup.</summary>
    public void Write(string slot, SaveFile save)
    {
        ArgumentNullException.ThrowIfNull(save);
        Directory.CreateDirectory(Folder);
        var path = PathOf(slot);
        var temp = path + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            var bytes = new UTF8Encoding(false).GetBytes(save.ToJson());
            stream.Write(bytes);
            stream.Flush(flushToDisk: true); // on disk before it replaces anything
        }

        if (File.Exists(path))
        {
            File.Replace(temp, path, BackupOf(slot), ignoreMetadataErrors: true);
        }
        else
        {
            File.Move(temp, path);
        }
    }

    /// <summary>
    /// The save in <paramref name="slot"/>, from its backup when the file is damaged or missing; null when empty. Throws
    /// <see cref="InvalidDataException"/> when both are damaged (the file's error) and <see cref="NotSupportedException"/>
    /// for a save from a newer game (never replaced by an older backup).
    /// </summary>
    public SaveRead? Read(string slot)
    {
        var path = PathOf(slot);
        var backup = BackupOf(slot);
        if (!File.Exists(path))
        {
            return File.Exists(backup) ? new SaveRead(Load(backup), FromBackup: true) : null;
        }

        InvalidDataException damage;
        try
        {
            return new SaveRead(Load(path), FromBackup: false);
        }
        catch (InvalidDataException ex) when (File.Exists(backup))
        {
            damage = ex;
        }

        try
        {
            return new SaveRead(Load(backup), FromBackup: true);
        }
        catch (InvalidDataException)
        {
            ExceptionDispatchInfo.Capture(damage).Throw();
            throw; // not reached
        }
    }

    private static SaveFile Load(string file) => SaveFile.Parse(File.ReadAllText(file));
}
