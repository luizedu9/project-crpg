namespace Crpg.Core.Tests;

/// <summary>
/// Finds PNGs under <c>assets/</c> with a visible pixel whose colour is not in the game palette (PROJECT_SPEC §6).
/// Fully transparent pixels are ignored; a semi-transparent pixel's colour must still be a palette colour.
/// </summary>
public static class PaletteCheck
{
    /// <summary>The palette, one <c>rrggbb</c> per line, relative to the repository root.</summary>
    public const string PalettePath = "assets/palette/db_aurora.hex";

    /// <summary>The folder whose PNGs are checked, relative to the repository root.</summary>
    public const string AssetsFolder = "assets";

    /// <summary>Returns one human-readable message per bad file; empty when every PNG keeps to the palette.</summary>
    public static IReadOnlyList<string> FindProblems(string repositoryRoot)
    {
        var palettePath = Path.Combine(repositoryRoot, PalettePath);
        if (!File.Exists(palettePath))
        {
            return [$"{PalettePath} is missing"];
        }

        var palette = File.ReadAllLines(palettePath)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .Select(line => Convert.ToUInt32(line, 16))
            .ToHashSet();

        var problems = new List<string>();
        var assets = Path.Combine(repositoryRoot, AssetsFolder);
        if (!Directory.Exists(assets))
        {
            return problems;
        }

        foreach (var file in Directory.EnumerateFiles(assets, "*.png", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(repositoryRoot, file).Replace('\\', '/');
            PngImage image;
            try
            {
                image = Png.Read(File.ReadAllBytes(file));
            }
            catch (InvalidDataException e)
            {
                problems.Add($"{relative}: cannot be read ({e.Message})");
                continue;
            }

            var offending = image.Pixels.Where(p => (p & 0xFF) != 0 && !palette.Contains(p >> 8)).ToList();
            if (offending.Count > 0)
            {
                var examples = string.Join(", ", offending.Distinct().Take(3).Select(p => $"#{p >> 8:x6}"));
                problems.Add($"{relative}: {offending.Count} pixels off the palette (e.g. {examples})");
            }
        }

        return problems;
    }
}
