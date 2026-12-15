using Crpg.Core.Saving;

namespace Crpg.Core.Tests.Saving;

/// <summary>
/// Save files are written safely (PROJECT_SPEC §4.11): a write replaces the slot in one step and keeps the previous save
/// as a backup, and a damaged or missing file is read from that backup.
/// </summary>
public sealed class SaveStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "crpg-saves-" + Guid.NewGuid().ToString("N"));
    private readonly SaveStore _store;
    private readonly SaveFile _save;

    public SaveStoreTests()
    {
        _store = new SaveStore(_folder);
        _save = SaveFile.Parse(File.ReadAllText(
            Path.Combine(SaveFileTests.Fixtures, $"v{SaveFile.CurrentFormat}_ruined_village.json")));
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private SaveFile Named(string mapName) => _save with { Meta = _save.Meta with { MapName = mapName } };

    [Fact]
    public void AnEmptySlot_ReadsNothing()
    {
        Assert.False(_store.Exists("slot1"));
        Assert.Null(_store.Read("slot1"));
    }

    [Fact]
    public void ASaveWritten_IsReadBack()
    {
        _store.Write("slot1", _save);

        var read = _store.Read("slot1")!;
        Assert.False(read.FromBackup);
        Assert.Equal(_save.ToJson(), read.Save.ToJson());
        Assert.False(File.Exists(_store.PathOf("slot1") + ".tmp"));
    }

    [Fact]
    public void ASecondWrite_KeepsTheFirstSaveAsTheBackup()
    {
        _store.Write("slot1", Named("First"));
        _store.Write("slot1", Named("Second"));

        Assert.Equal("Second", _store.Read("slot1")!.Save.Meta.MapName);
        Assert.Equal("First", SaveFile.Parse(File.ReadAllText(_store.BackupOf("slot1"))).Meta.MapName);
    }

    [Fact]
    public void ADamagedFile_IsReadFromItsBackup()
    {
        _store.Write("slot1", Named("First"));
        _store.Write("slot1", Named("Second"));
        File.WriteAllText(_store.PathOf("slot1"), "{\"format\":2,\"meta\":{\"sav"); // cut off mid-write

        var read = _store.Read("slot1")!;
        Assert.True(read.FromBackup);
        Assert.Equal("First", read.Save.Meta.MapName);
    }

    [Fact]
    public void AMissingFile_WithItsBackupLeft_IsReadFromTheBackup()
    {
        _store.Write("slot1", Named("First"));
        _store.Write("slot1", Named("Second"));
        File.Delete(_store.PathOf("slot1"));

        Assert.True(_store.Exists("slot1"));
        Assert.Equal("First", _store.Read("slot1")!.Save.Meta.MapName);
    }

    [Fact]
    public void ALeftoverTempFile_IsIgnored_AndTheNextWriteGoesThrough()
    {
        _store.Write("slot1", Named("First"));
        File.WriteAllText(_store.PathOf("slot1") + ".tmp", "half a save"); // a crash before the swap

        Assert.Equal("First", _store.Read("slot1")!.Save.Meta.MapName);
        _store.Write("slot1", Named("Second"));
        Assert.Equal("Second", _store.Read("slot1")!.Save.Meta.MapName);
    }

    [Fact]
    public void FileAndBackupBothDamaged_IsInvalidData()
    {
        _store.Write("slot1", _save);
        _store.Write("slot1", _save);
        File.WriteAllText(_store.PathOf("slot1"), "broken");
        File.WriteAllText(_store.BackupOf("slot1"), "broken too");

        Assert.Throws<InvalidDataException>(() => _store.Read("slot1"));
    }

    [Fact]
    public void ASaveFromANewerGame_IsNeverSwappedForItsOlderBackup()
    {
        _store.Write("slot1", _save);
        _store.Write("slot1", _save with { Format = SaveFile.CurrentFormat + 1 });

        Assert.Throws<NotSupportedException>(() => _store.Read("slot1"));
    }
}
