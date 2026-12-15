namespace Crpg.Core.Tests;

/// <summary>Throwaway repository tree on disk for testing <see cref="DocsCoverage"/>; deleted on dispose.</summary>
public sealed class TempRepository : IDisposable
{
    /// <summary>Creates an empty repository root containing only <c>project.godot</c>.</summary>
    public TempRepository()
    {
        Root = Path.Combine(Path.GetTempPath(), "crpg-docs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
        Write("project.godot", string.Empty);
    }

    /// <summary>Absolute path of the repository root.</summary>
    public string Root { get; }

    /// <summary>Writes a file at a root-relative path, creating folders as needed.</summary>
    public void Write(string relativePath, string content)
    {
        var path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    /// <summary>Writes a binary file at a root-relative path, creating folders as needed.</summary>
    public void WriteBytes(string relativePath, byte[] content)
    {
        var path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
    }

    /// <summary>Deletes the repository tree.</summary>
    public void Dispose() => Directory.Delete(Root, recursive: true);
}
