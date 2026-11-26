namespace Crpg.Core.Tests;

/// <summary>Enforces valid document references (PROJECT_SPEC §9).</summary>
public sealed class DocsReferencesTests
{
    [Fact]
    public void Repository_HasNoBrokenReferences()
    {
        var root = DocsCoverage.FindRepositoryRoot(AppContext.BaseDirectory);

        var problems = DocsReferences.FindProblems(root);

        Assert.True(problems.Count == 0, "Broken document references:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void ExistingSections_AreAccepted()
    {
        using var repo = DocsRepo();
        repo.Write("src/Lib/Thing.cs", "// Rulebook §4.2, §9 and PROJECT_SPEC §3.1");

        Assert.Empty(DocsReferences.FindProblems(repo.Root));
    }

    [Fact]
    public void MissingSection_IsReported()
    {
        using var repo = DocsRepo();
        // Split so the scan of this very file doesn't see a broken citation.
        repo.Write("src/Lib/Thing.cs", "// Rulebook " + "§4.2, §7.29");

        var problem = Assert.Single(DocsReferences.FindProblems(repo.Root));
        Assert.Contains("src/Lib/Thing.cs cites Rulebook " + "§7.29", problem);
    }

    [Fact]
    public void RemovedDocMention_IsReported()
    {
        using var repo = DocsRepo();
        repo.Write("game/Ui/README.md", $"see {DocsReferences.RemovedDoc}");

        var problem = Assert.Single(DocsReferences.FindProblems(repo.Root));
        Assert.Contains("game/Ui/README.md mentions the deleted", problem);
    }

    [Fact]
    public void MissingRulebook_IsReported()
    {
        using var repo = new TempRepository();
        repo.Write(DocsReferences.ProjectSpecPath, "## 1. Project");

        var problem = Assert.Single(DocsReferences.FindProblems(repo.Root));
        Assert.Contains("Rulebook.md is missing", problem);
    }

    private static TempRepository DocsRepo()
    {
        var repo = new TempRepository();
        repo.Write(DocsReferences.RulebookPath, "## 4. The battlefield\n### 4.2 Distance\n## 9. Magic\n");
        repo.Write(DocsReferences.ProjectSpecPath, "## 3. Architecture\n### 3.1 Layers\n");
        return repo;
    }
}
