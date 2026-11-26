using System.Text.RegularExpressions;

namespace Crpg.Core.Tests;

/// <summary>
/// Finds broken document references (PROJECT_SPEC §9): mentions of the deleted magic spec, and <c>Rulebook §N</c> /
/// <c>PROJECT_SPEC §N</c> citations naming a section the document doesn't have.
/// </summary>
public static class DocsReferences
{
    /// <summary>Name of the deleted magic document; built so this file doesn't mention it.</summary>
    public static readonly string RemovedDoc = "MAGIC" + "_SPEC";

    /// <summary>Path of the Rulebook, relative to the repository root.</summary>
    public const string RulebookPath = "docs/Rulebook.md";

    /// <summary>Path of the technical reference, relative to the repository root.</summary>
    public const string ProjectSpecPath = "docs/PROJECT_SPEC.md";

    /// <summary>Folders whose files are scanned.</summary>
    public static readonly IReadOnlyList<string> ScannedRoots = ["src", "game", "tests", "addons", "content"];

    /// <summary>Single files scanned besides the folders.</summary>
    public static readonly IReadOnlyList<string> ScannedFiles = ["CLAUDE.md", "docs/CODEMAP.md", ProjectSpecPath];

    private static readonly string[] Extensions = [".cs", ".md", ".gd", ".tres", ".tscn"];

    private static readonly HashSet<string> IgnoredFolderNames =
        new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", ".godot" };

    private static readonly Regex Heading = new(@"^#{2,4} (\d+(?:\.\d+)*)\.? ", RegexOptions.Multiline);

    private static readonly Regex Citation = new(@"\b(Rulebook|PROJECT_SPEC) (§\d+(?:\.\d+)*(?:, §\d+(?:\.\d+)*)*)");

    /// <summary>Returns one human-readable message per broken reference; empty when every reference is valid.</summary>
    public static IReadOnlyList<string> FindProblems(string repositoryRoot)
    {
        var problems = new List<string>();
        var sections = new Dictionary<string, HashSet<string>>
        {
            ["Rulebook"] = SectionsOf(repositoryRoot, RulebookPath, problems),
            ["PROJECT_SPEC"] = SectionsOf(repositoryRoot, ProjectSpecPath, problems),
        };

        foreach (var file in ScannedPaths(repositoryRoot))
        {
            var relative = Path.GetRelativePath(repositoryRoot, file).Replace('\\', '/');
            var text = File.ReadAllText(file);
            if (text.Contains(RemovedDoc, StringComparison.Ordinal))
            {
                problems.Add($"{relative} mentions the deleted {RemovedDoc}.");
            }

            CheckCitations(text, relative, sections, problems);
        }

        return problems;
    }

    private static void CheckCitations(
        string text, string relative, Dictionary<string, HashSet<string>> sections, List<string> problems)
    {
        foreach (Match match in Citation.Matches(text))
        {
            var known = sections[match.Groups[1].Value];
            if (known.Count == 0)
            {
                continue;
            }

            foreach (var section in match.Groups[2].Value.Split(", ").Select(s => s.TrimStart('§')))
            {
                if (!known.Contains(section))
                {
                    problems.Add($"{relative} cites {match.Groups[1].Value} §{section}, which doesn't exist.");
                }
            }
        }
    }

    private static HashSet<string> SectionsOf(string root, string relativePath, List<string> problems)
    {
        var path = Path.Combine(root, relativePath);
        if (!File.Exists(path))
        {
            problems.Add($"{relativePath} is missing.");
            return [];
        }

        return Heading.Matches(File.ReadAllText(path)).Select(m => m.Groups[1].Value).ToHashSet();
    }

    private static IEnumerable<string> ScannedPaths(string root)
    {
        var singles = ScannedFiles.Select(f => Path.Combine(root, f)).Where(File.Exists);
        var inFolders = ScannedRoots
            .Select(r => Path.Combine(root, r))
            .Where(Directory.Exists)
            .SelectMany(Walk)
            .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase));
        return singles.Concat(inFolders);
    }

    private static IEnumerable<string> Walk(string folder)
    {
        foreach (var file in Directory.EnumerateFiles(folder))
        {
            yield return file;
        }

        var children = Directory.EnumerateDirectories(folder)
            .Where(child => !IgnoredFolderNames.Contains(Path.GetFileName(child)));
        foreach (var file in children.SelectMany(Walk))
        {
            yield return file;
        }
    }
}
