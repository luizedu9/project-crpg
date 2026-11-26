namespace Crpg.Core.Tests;

/// <summary>Finds violations of the folder documentation rules (PROJECT_SPEC §9) in a repository tree.</summary>
public static class DocsCoverage
{
    /// <summary>Top-level folders whose code folders must be documented.</summary>
    public static readonly IReadOnlyList<string> ScannedRoots = ["src", "game"];

    /// <summary>Path of the code map, relative to the repository root.</summary>
    public const string CodemapPath = "docs/CODEMAP.md";

    private static readonly HashSet<string> IgnoredFolderNames =
        new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", ".godot" };

    /// <summary>Walks up from <paramref name="startDirectory"/> to the folder that holds <c>project.godot</c>.</summary>
    public static string FindRepositoryRoot(string startDirectory)
    {
        for (var dir = new DirectoryInfo(startDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "project.godot")))
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException($"No project.godot found above '{startDirectory}'.");
    }

    /// <summary>Returns one human-readable message per rule violation; empty when the docs are complete.</summary>
    public static IReadOnlyList<string> FindProblems(string repositoryRoot)
    {
        var problems = new List<string>();
        var codemapFile = Path.Combine(repositoryRoot, CodemapPath);
        var codemap = File.Exists(codemapFile) ? File.ReadAllText(codemapFile) : null;
        if (codemap is null)
        {
            problems.Add($"{CodemapPath} is missing.");
        }

        foreach (var folder in DocumentedFolders(repositoryRoot))
        {
            var relative = ToRelative(repositoryRoot, folder);
            CheckReadme(folder, relative, problems);
            if (codemap is not null && !codemap.Contains($"`{relative}/`", StringComparison.Ordinal))
            {
                problems.Add($"{relative}/ is not listed in {CodemapPath} (expected `{relative}/`).");
            }
        }

        return problems;
    }

    private static void CheckReadme(string folder, string relative, List<string> problems)
    {
        var readmeFile = Path.Combine(folder, "README.md");
        var csFiles = Directory.GetFiles(folder, "*.cs").Select(Path.GetFileName).OfType<string>().ToList();
        if (!File.Exists(readmeFile))
        {
            if (csFiles.Count > 0)
            {
                problems.Add($"{relative}/ contains .cs files but has no README.md.");
            }

            return;
        }

        var readme = File.ReadAllText(readmeFile);
        foreach (var file in csFiles.Where(f => !readme.Contains(f, StringComparison.Ordinal)))
        {
            problems.Add($"{relative}/{file} is not mentioned in {relative}/README.md.");
        }
    }

    /// <summary>Folders under the scanned roots that contain .cs files or a README.md.</summary>
    private static IEnumerable<string> DocumentedFolders(string repositoryRoot)
    {
        return ScannedRoots
            .Select(root => Path.Combine(repositoryRoot, root))
            .Where(Directory.Exists)
            .SelectMany(EnumerateFoldersSkippingIgnored)
            .Where(dir => File.Exists(Path.Combine(dir, "README.md"))
                          || Directory.EnumerateFiles(dir, "*.cs").Any())
            .OrderBy(dir => dir, StringComparer.Ordinal);
    }

    private static IEnumerable<string> EnumerateFoldersSkippingIgnored(string folder)
    {
        yield return folder;
        var children = Directory.EnumerateDirectories(folder)
            .Where(child => !IgnoredFolderNames.Contains(Path.GetFileName(child)));
        foreach (var descendant in children.SelectMany(EnumerateFoldersSkippingIgnored))
        {
            yield return descendant;
        }
    }

    private static string ToRelative(string root, string folder) =>
        Path.GetRelativePath(root, folder).Replace('\\', '/');
}
