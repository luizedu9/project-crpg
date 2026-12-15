using Crpg.Core.Battle;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Saving;
using Crpg.Game.Data;

namespace Crpg.Game.Battle;

/// <summary>
/// Builds a map's battle setup and restores a saved map over it (PROJECT_SPEC §4.11) — the same way for the battle scene
/// and the headless save check (<see cref="SaveCheck"/>).
/// </summary>
public static class MapRestore
{
    /// <summary>The setup of <paramref name="encounter"/> on <paramref name="map"/>.</summary>
    public static BattleSetup Setup(EncounterResource encounter, GridMap map, EncounterContent content, bool campaign)
    {
        ArgumentNullException.ThrowIfNull(encounter);
        ArgumentNullException.ThrowIfNull(content);
        return new BattleSetup(map, content.Placements, Water: content.Water, Mode: content.Mode,
            Ground: content.Ground, Campaign: campaign)
        {
            HeroLevel = encounter.HeroLevel,
        };
    }

    /// <summary>
    /// An engine for <paramref name="setup"/> in the saved <paramref name="state"/>: items are the setup's own, else any
    /// in the content (<see cref="ItemCatalog"/>); ids pass through <see cref="SaveContent.Aliases"/>; what changed since
    /// the save is told in <paramref name="warnings"/>.
    /// </summary>
    public static BattleEngine Restore(
        BattleSetup setup, BattleSnapshot state, IDiceRoller dice, ReactionPolicy? policy, ICollection<string> warnings)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var own = setup.Units.SelectMany(u => u.Definition.Items.Select(s => s.Item)
                .Concat(u.Definition.Shop.Select(o => o.Item)))
            .DistinctBy(i => i.Id)
            .ToDictionary(i => i.Id);
        return BattleEngine.Restore(setup, state, id => own.GetValueOrDefault(id) ?? ItemCatalog.Find(id), dice, policy,
            SaveContent.Aliases, warnings);
    }
}
