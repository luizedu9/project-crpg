using Crpg.Core.Dice;
using Crpg.Core.Saving;
using Crpg.Game.Data;
using Crpg.Game.Presentation.Board;
using Godot;

namespace Crpg.Game.Battle;

/// <summary>
/// The headless save check (PROJECT_SPEC §4.11, <c>--check-saves[=folder]</c>): every <c>*.json</c> save in the folder
/// (<c>user://saves</c> by default) is upgraded and each of its maps restored against today's content, printing what
/// changed. A save that can't be loaded fails the run.
/// </summary>
public static class SaveCheck
{
    /// <summary>Checks the saves in <paramref name="folder"/> ("" = the player's saves); returns the exit code.</summary>
    public static int Run(string folder)
    {
        var path = folder.Length == 0 ? "user://saves" : folder;
        var directory = path.Contains("://", StringComparison.Ordinal) ? ProjectSettings.GlobalizePath(path) : path;
        var files = Directory.Exists(directory) ? Directory.GetFiles(directory, "*.json").Order().ToList() : [];
        GD.Print($"Save check: {files.Count} save(s) in {directory}.");
        var failed = 0;
        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            try
            {
                var save = SaveFile.Parse(File.ReadAllText(file));
                var warnings = Check(save);
                GD.Print($"  OK      {name} (format {save.Format}, {save.Data.Maps.Count} map(s))");
                foreach (var warning in warnings)
                {
                    GD.Print($"          - {warning}");
                }
            }
            catch (Exception ex) when (ex is InvalidDataException or NotSupportedException or InvalidOperationException)
            {
                failed++;
                GD.PrintErr($"  FAILED  {name}: {ex.Message}");
            }
        }

        GD.Print($"Save check: {files.Count - failed} of {files.Count} load.");
        return failed == 0 ? 0 : 1;
    }

    private static List<string> Check(SaveFile save)
    {
        if (SaveContent.MapPath(save.Data.MapId) is null)
        {
            throw new InvalidDataException($"The save's map '{save.Data.MapId}' no longer exists.");
        }

        var warnings = new List<string>();
        foreach (var map in save.Data.Maps)
        {
            if (SaveContent.MapPath(map.MapId) is not { } path)
            {
                warnings.Add($"The map '{map.MapId}' no longer exists; its saved state would be dropped.");
                continue;
            }

            var encounter = GD.Load<EncounterResource>(path);
            var scene = encounter.Map.Instantiate();
            try
            {
                var terrain = scene.GetNodeOrNull<TileMapLayer>(BoardView.TerrainNodeName)
                    ?? throw new InvalidOperationException($"Map '{path}' has no '{BoardView.TerrainNodeName}' layer.");
                var grid = ContentMapper.ToGridMap(terrain, scene.GetNodeOrNull<TileMapLayer>(BoardView.PropsNodeName));
                var setup = MapRestore.Setup(encounter, grid, ContentMapper.ToEncounter(encounter), campaign: true);
                MapRestore.Restore(setup, map.State, new SeededDiceRoller(1), null, warnings);
            }
            finally
            {
                scene.Free();
            }
        }

        return warnings;
    }
}
