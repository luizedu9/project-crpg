namespace Crpg.Core.Tests;

/// <summary>Enforces the folder documentation system (PROJECT_SPEC §9).</summary>
public sealed class DocsCoverageTests
{
    [Fact]
    public void Repository_HasNoDocsCoverageProblems()
    {
        var root = DocsCoverage.FindRepositoryRoot(AppContext.BaseDirectory);

        var problems = DocsCoverage.FindProblems(root);

        Assert.True(problems.Count == 0, "Docs coverage problems:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void FullyDocumentedTree_HasNoProblems()
    {
        using var repo = new TempRepository();
        repo.Write("src/Lib/Thing.cs", "");
        repo.Write("src/Lib/README.md", "### `Thing.cs`");
        repo.Write("docs/CODEMAP.md", "| `src/Lib/` |");

        Assert.Empty(DocsCoverage.FindProblems(repo.Root));
    }

    [Fact]
    public void FolderWithCodeButNoReadme_IsReported()
    {
        using var repo = new TempRepository();
        repo.Write("game/Ui/Hud.cs", "");
        repo.Write("docs/CODEMAP.md", "| `game/Ui/` |");

        var problem = Assert.Single(DocsCoverage.FindProblems(repo.Root));
        Assert.Contains("game/Ui/ contains .cs files but has no README.md", problem);
    }

    [Fact]
    public void CsFileNotMentionedInReadme_IsReported()
    {
        using var repo = new TempRepository();
        repo.Write("src/Lib/Thing.cs", "");
        repo.Write("src/Lib/Other.cs", "");
        repo.Write("src/Lib/README.md", "### `Thing.cs`");
        repo.Write("docs/CODEMAP.md", "| `src/Lib/` |");

        var problem = Assert.Single(DocsCoverage.FindProblems(repo.Root));
        Assert.Contains("src/Lib/Other.cs is not mentioned", problem);
    }

    [Fact]
    public void FolderMissingFromCodemap_IsReported()
    {
        using var repo = new TempRepository();
        repo.Write("src/Lib/README.md", "# src/Lib");
        repo.Write("src/Lib/Sub/README.md", "# src/Lib/Sub");
        repo.Write("docs/CODEMAP.md", "| `src/Lib/` |");

        var problem = Assert.Single(DocsCoverage.FindProblems(repo.Root));
        Assert.Contains("src/Lib/Sub/ is not listed", problem);
    }

    [Fact]
    public void MissingCodemap_IsReported()
    {
        using var repo = new TempRepository();

        var problem = Assert.Single(DocsCoverage.FindProblems(repo.Root));
        Assert.Contains("CODEMAP.md is missing", problem);
    }

    [Fact]
    public void GeneratedFolders_AreIgnored()
    {
        using var repo = new TempRepository();
        repo.Write("src/Lib/obj/Generated.cs", "");
        repo.Write("src/Lib/bin/Other.cs", "");
        repo.Write("docs/CODEMAP.md", "");

        Assert.Empty(DocsCoverage.FindProblems(repo.Root));
    }
}
