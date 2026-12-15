using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Renamed content for saved games (PROJECT_SPEC §4.11), edited as <c>content/settings/save_aliases.tres</c>: old id →
/// new id per kind. Renaming a released item, unit, condition or map id adds a line here so older saves still load.
/// </summary>
[GlobalClass]
public partial class SaveAliasesResource : Resource
{
    /// <summary>Item ids.</summary>
    [Export] public Godot.Collections.Dictionary<string, string> Items { get; set; } = [];

    /// <summary>Unit ids (spawn ids and heroes).</summary>
    [Export] public Godot.Collections.Dictionary<string, string> Units { get; set; } = [];

    /// <summary>Condition ids.</summary>
    [Export] public Godot.Collections.Dictionary<string, string> Conditions { get; set; } = [];

    /// <summary>Map ids (<see cref="EncounterResource.Id"/>).</summary>
    [Export] public Godot.Collections.Dictionary<string, string> Maps { get; set; } = [];
}
