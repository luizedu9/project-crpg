namespace Crpg.Core.Tests;

/// <summary>Enforces the art palette (PROJECT_SPEC §6): every PNG under <c>assets/</c> uses only palette colours.</summary>
public sealed class PaletteCheckTests
{
    private const uint PaletteRed = 0xff0000ff;
    private const uint PaletteWhite = 0xffffffff;
    private const uint OffPalette = 0x123456ff;

    [Fact]
    public void Repository_AssetsUseOnlyPaletteColours()
    {
        var root = DocsCoverage.FindRepositoryRoot(AppContext.BaseDirectory);

        var problems = PaletteCheck.FindProblems(root);

        Assert.True(problems.Count == 0, "PNGs off the palette (PROJECT_SPEC §6):\n" + string.Join("\n", problems));
    }

    [Fact]
    public void PaletteColours_AreAccepted()
    {
        using var repo = PaletteRepo();
        repo.WriteBytes("assets/icon.png", Png.WriteRgba(2, 1, [PaletteRed, PaletteWhite]));

        Assert.Empty(PaletteCheck.FindProblems(repo.Root));
    }

    [Fact]
    public void OffPaletteColour_IsReported()
    {
        using var repo = PaletteRepo();
        repo.WriteBytes("assets/units/hero.png", Png.WriteRgba(2, 1, [PaletteRed, OffPalette]));

        var problem = Assert.Single(PaletteCheck.FindProblems(repo.Root));
        Assert.Contains("assets/units/hero.png: 1 pixels off the palette", problem);
        Assert.Contains("#123456", problem);
    }

    [Fact]
    public void FullyTransparentPixel_IsIgnored()
    {
        using var repo = PaletteRepo();
        repo.WriteBytes("assets/icon.png", Png.WriteRgba(2, 1, [PaletteRed, OffPalette & 0xFFFFFF00]));

        Assert.Empty(PaletteCheck.FindProblems(repo.Root));
    }

    [Fact]
    public void SemiTransparentOffPalettePixel_IsReported()
    {
        using var repo = PaletteRepo();
        repo.WriteBytes("assets/icon.png", Png.WriteRgba(1, 1, [(OffPalette & 0xFFFFFF00) | 0x80]));

        Assert.Single(PaletteCheck.FindProblems(repo.Root));
    }

    [Fact]
    public void MissingPalette_IsReported()
    {
        using var repo = new TempRepository();

        var problem = Assert.Single(PaletteCheck.FindProblems(repo.Root));
        Assert.Contains("db_aurora.hex is missing", problem);
    }

    private static TempRepository PaletteRepo()
    {
        var repo = new TempRepository();
        repo.Write(PaletteCheck.PalettePath, "ff0000\nffffff\n");
        return repo;
    }
}
