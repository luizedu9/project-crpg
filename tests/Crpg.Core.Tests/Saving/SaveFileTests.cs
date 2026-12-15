using System.Text.Json.Nodes;
using Crpg.Core.Saving;
using Crpg.Core.Saving.Migrations;

namespace Crpg.Core.Tests.Saving;

/// <summary>
/// Save files never get lost to an update (PROJECT_SPEC §4.11): every older format upgrades, every format has a real save
/// as a fixture, a newer save is refused, and the format's shape can't change unnoticed.
/// </summary>
public sealed class SaveFileTests
{
    /// <summary>The fixtures folder: one or more real saves per format, <c>v&lt;format&gt;_*.json</c>.</summary>
    public static string Fixtures =>
        Path.Combine(DocsCoverage.FindRepositoryRoot(AppContext.BaseDirectory), "tests", "Crpg.Core.Tests", "Saving", "Fixtures");

    private static string ShapeFile =>
        Path.Combine(DocsCoverage.FindRepositoryRoot(AppContext.BaseDirectory), "tests", "Crpg.Core.Tests", "Saving", "SaveShape.txt");

    [Fact]
    public void AFormatOneSave_IsUpgraded_WithMapsById_AndItsTimeInUtc()
    {
        var save = SaveFile.Parse(File.ReadAllText(Path.Combine(Fixtures, "v1_ruined_village.json")));

        Assert.Equal(SaveFile.CurrentFormat, save.Format);
        Assert.Equal(("ruined_village", "ruined_village"), (save.Data.MapId, save.Data.StartedAt));
        Assert.Equal("ruined_village", Assert.Single(save.Data.Maps).MapId);
        Assert.NotEmpty(save.Data.Maps[0].State.Units);
        Assert.Equal("Ruined Village", save.Meta.MapName);
        Assert.Equal(new DateTimeOffset(new DateTime(2026, 12, 3, 13, 20, 0, DateTimeKind.Local)), save.Meta.SavedAt);
    }

    [Fact]
    public void EveryFormat_HasARealSaveAsFixture_AndEachLoads()
    {
        for (var format = 1; format <= SaveFile.CurrentFormat; format++)
        {
            var files = Directory.GetFiles(Fixtures, $"v{format}_*.json");
            Assert.True(files.Length > 0,
                $"No fixture for save format {format}: keep a real save of every format in {Fixtures} (PROJECT_SPEC §4.11).");
            foreach (var file in files)
            {
                Assert.Equal(SaveFile.CurrentFormat, SaveFile.Parse(File.ReadAllText(file)).Format);
            }
        }
    }

    [Fact]
    public void EveryOlderFormat_HasAnUpgradeStep()
    {
        Assert.Equal(Enumerable.Range(1, SaveFile.CurrentFormat - 1), SaveMigrations.StepsFrom.Order());
    }

    [Fact]
    public void ASaveFromANewerGame_IsRefused()
    {
        var newer = JsonNode.Parse(File.ReadAllText(Path.Combine(Fixtures, $"v{SaveFile.CurrentFormat}_ruined_village.json")))!;
        newer["format"] = SaveFile.CurrentFormat + 1;

        Assert.Throws<NotSupportedException>(() => SaveFile.Parse(newer.ToJsonString()));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{\"meta\": {}}")]
    [InlineData("{\"format\": 2}")]
    public void DamagedData_IsInvalidData(string json)
    {
        Assert.Throws<InvalidDataException>(() => SaveFile.Parse(json));
    }

    [Fact]
    public void ASaveWrittenAndReadAgain_IsTheSame()
    {
        var json = File.ReadAllText(Path.Combine(Fixtures, $"v{SaveFile.CurrentFormat}_ruined_village.json"));

        Assert.Equal(json, SaveFile.Parse(json).ToJson());
    }

    [Fact]
    public void TheSaveFormat_KeepsItsShape()
    {
        var expected = File.ReadAllLines(ShapeFile).Where(l => l.Length > 0 && !l.StartsWith('#')).ToList();
        var actual = SaveShape.Describe(typeof(SaveFile));

        var added = actual.Except(expected).ToList();
        var removed = expected.Except(actual).ToList();
        Assert.True(added.Count == 0 && removed.Count == 0,
            "The save format changed (PROJECT_SPEC §4.11). If old saves still read the same — a new field with a default — "
            + "copy the new lines into tests/Crpg.Core.Tests/Saving/SaveShape.txt. Otherwise (a rename, a removed field or enum "
            + "name, a new meaning) bump SaveFile.CurrentFormat, add an upgrade step and a fixture of the old format first.\n"
            + $"Added:\n  {string.Join("\n  ", added)}\nRemoved:\n  {string.Join("\n  ", removed)}");
    }
}
