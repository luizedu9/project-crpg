using Godot;

namespace Crpg.Game.Data;

/// <summary>Unit content (Rulebook §3) edited as <c>content/units/*.tres</c>, including which visual scene shows it (PROJECT_SPEC §7).</summary>
[GlobalClass]
public partial class UnitResource : Resource
{
    /// <summary>Content id (e.g. <c>ash_kin_marauder</c>); also the prefix of generated unit ids.</summary>
    [Export] public string Id { get; set; } = "";

    /// <summary>UI name.</summary>
    [Export] public string Name { get; set; } = "";

    /// <summary>Base hit points (max HP adds 3 per Resilience).</summary>
    [Export] public int MaxHp { get; set; } = 10;

    /// <summary>
    /// Natural armor (Rulebook §3.2, §8.8): added to the base Defense of 10 with any armor and shield worn (Crag Hound
    /// +4, Stone Colossus +5); 0 for units that rely on armor.
    /// </summary>
    [Export] public int NaturalArmor { get; set; }

    /// <summary>
    /// Resistance (positive) or Vulnerability (negative) per damage type (Rulebook §2.3), keyed by the
    /// <see cref="Crpg.Core.Abilities.DamageType"/> name ("Physical", "Fire", …): Stone Colossus Physical 3.
    /// </summary>
    [Export] public Godot.Collections.Dictionary<string, int> Resistances { get; set; } = new();

    /// <summary>Movement points per turn.</summary>
    [Export] public int Stride { get; set; } = 6;

    /// <summary>Might: damage, defense against melee, max kinetic (0–4).</summary>
    [Export(PropertyHint.Range, "0,4")] public int Might { get; set; }

    /// <summary>Finesse: attack rolls, defense against ranged, initiative (0–4).</summary>
    [Export(PropertyHint.Range, "0,4")] public int Finesse { get; set; }

    /// <summary>Intellect: duration of conditions it causes, max mana (0–4).</summary>
    [Export(PropertyHint.Range, "0,4")] public int Intellect { get; set; }

    /// <summary>Resilience: max HP, maximum Heat (0–4).</summary>
    [Export(PropertyHint.Range, "0,4")] public int Resilience { get; set; }

    /// <summary>Starting items (Rulebook §8): weapons and ammunition, with quantities and what starts equipped.</summary>
    [Export] public Godot.Collections.Array<ItemStackResource> Items { get; set; } = [];

    /// <summary>Abilities not tied to a weapon (e.g. a Crag Hound's bite).</summary>
    [Export] public Godot.Collections.Array<AbilityResource> InnateAbilities { get; set; } = [];

    /// <summary>Known spells (PROJECT_SPEC §4.5), usable with any weapon.</summary>
    [Export] public Godot.Collections.Array<SpellResource> Spells { get; set; } = [];


    /// <summary>Never acts (Training Construct, Rulebook §19): no unarmed Strike, so no Opportunity Attacks.</summary>
    [Export] public bool NeverActs { get; set; }

    /// <summary>Base mana (max mana adds 2 per Intellect; starts full); 0 = none.</summary>
    [Export] public int MaxMana { get; set; }

    /// <summary>Gold carried at the start (Rulebook §8.7; heroes 50); 0 = none.</summary>
    [Export] public int Gold { get; set; }

    /// <summary>XP every hero gains when this enemy is defeated (Rulebook §3.4); 0 = none.</summary>
    [Export] public int XpReward { get; set; }

    /// <summary>A creature's fixed level (Rulebook §3.4, §19): HP, Mana and spell dice grow with it. Heroes ignore it.</summary>
    [Export(PropertyHint.Range, "1,12")] public int Level { get; set; } = 1;

    /// <summary>What a vendor sells (Rulebook §8.7); empty = not a vendor. Only for neutral characters.</summary>
    [Export] public Godot.Collections.Array<ShopOfferResource> Shop { get; set; } = [];

    /// <summary>A vendor's greeting when the party talks to it (UI text); empty = a default line.</summary>
    [Export(PropertyHint.MultilineText)] public string Greeting { get; set; } = "";

    /// <summary>Visual scene (root implements <c>IUnitVisual</c>); null uses the unit view's default shape visual.</summary>
    [Export] public PackedScene? VisualScene { get; set; }

    /// <summary>Turn-order portrait (square works best); null shows the name's initials.</summary>
    [Export] public Texture2D? Portrait { get; set; }

    /// <summary>
    /// Heat looks' portraits (PROJECT_SPEC §6): three — Ice, Warm, Fire — shown by the unit's Heat in place of
    /// <see cref="Portrait"/>; empty = <see cref="Portrait"/> always.
    /// </summary>
    [Export] public Godot.Collections.Array<Texture2D> HeatPortraits { get; set; } = [];
}
