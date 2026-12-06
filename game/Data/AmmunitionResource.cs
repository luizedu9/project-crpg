using Crpg.Core.Items;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Ammunition content edited as <c>content/ammunition/*.tres</c> (Rulebook §8): stacks, fits the Ammunition slot.</summary>
[GlobalClass]
public partial class AmmunitionResource : ItemResource
{
    /// <summary>Kind of ammunition (which abilities can spend it).</summary>
    [Export] public AmmoType AmmoType { get; set; }

    /// <summary>Extra dice added to a hit's damage roll (Lead Slug <c>1d4</c>); empty = none.</summary>
    [Export] public string BonusDamage { get; set; } = "";

    /// <summary>Effects on the target after a hit's damage (only a heating effect for now: Thermite Arrow).</summary>
    [Export] public Godot.Collections.Array<SpellEffectResource> OnHit { get; set; } = [];
}
