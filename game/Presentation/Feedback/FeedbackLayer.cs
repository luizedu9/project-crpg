using Crpg.Core.Abilities;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>World-space layer above the units for floating numbers and ability effects. Never decides outcomes.</summary>
public partial class FeedbackLayer : Node2D
{
    /// <summary>VisualId → effect scene lookup.</summary>
    [Export] public VfxLibrary Vfx { get; set; } = null!;

    /// <summary>Color of damage numbers.</summary>
    [Export] public Color DamageColor { get; set; } = new("ff6262");

    /// <summary>Color of healing numbers ("+5").</summary>
    [Export] public Color HealColor { get; set; } = new("00de6a");

    /// <summary>Color of "Miss".</summary>
    [Export] public Color MissColor { get; set; } = new("cccccc");

    /// <summary>Color of "Critical!".</summary>
    [Export] public Color CriticalColor { get; set; } = new("ffd510");

    /// <summary>Color of neutral info text ("Pushed 3").</summary>
    [Export] public Color InfoColor { get; set; } = new("eeeeee");

    /// <summary>Color of Heat changes ("+3 Heat", "−2 Heat").</summary>
    [Export] public Color HeatColor { get; set; } = new("ff7f00");

    /// <summary>Color of kinetic changes.</summary>
    [Export] public Color KineticColor { get; set; } = new("ffd510");

    /// <summary>Color of mana changes.</summary>
    [Export] public Color ManaColor { get; set; } = new("90b0ff");

    /// <summary>Color of floating Catalyst / Solvent / Precipitate changes (Chemistry green).</summary>
    [Export] public Color ComponentColor { get; set; } = new("96dc19");

    /// <summary>Color of a gained condition ("Overheated!").</summary>
    [Export] public Color ConditionColor { get; set; } = new("e673ff");

    /// <summary>Extra pixels above damage numbers for resource and info text.</summary>
    [Export] public float ResourceTextLift { get; set; } = 26f;

    /// <summary>Font size of floating text.</summary>
    [Export] public int FontSize { get; set; } = 26;

    /// <summary>Pixels floating text rises.</summary>
    [Export] public float RiseDistance { get; set; } = 48f;

    /// <summary>Seconds floating text lives.</summary>
    [Export] public float FloatSeconds { get; set; } = 0.9f;

    /// <summary>Pixels above the unit center where text starts.</summary>
    [Export] public float TextOffset { get; set; } = 30f;

    /// <summary>
    /// Floats <c>-amount</c> above <paramref name="world"/> in its type's colour (<see cref="DamageColors"/>;
    /// <see cref="DamageColor"/> without a type, e.g. HP spent on a spell); does not block.
    /// </summary>
    public void ShowDamage(Vector2 world, int amount, DamageType? type = null) =>
        Float(world, $"-{amount}", DamageColors.For(type) ?? DamageColor);

    /// <summary>Floats a healed amount ("+5") at <paramref name="world"/>.</summary>
    public void ShowHeal(Vector2 world, int amount) => Float(world, $"+{amount}", HealColor);

    /// <summary>Floats "Miss" above <paramref name="world"/>; does not block.</summary>
    public void ShowMiss(Vector2 world) => Float(world, "Miss", MissColor);

    /// <summary>Floats "Critical!" above <paramref name="world"/>; does not block.</summary>
    public void ShowCritical(Vector2 world) => Float(world, "Critical!", CriticalColor);

    /// <summary>Floats "Graze" above <paramref name="world"/> (half damage, Rulebook §2.2); does not block.</summary>
    public void ShowGraze(Vector2 world) => Float(world, "Graze", MissColor);

    /// <summary>Floats neutral info text (e.g. "Pushed 3") above <paramref name="world"/>; does not block.</summary>
    public void ShowInfo(Vector2 world, string text) => Float(world, text, InfoColor, ResourceTextLift);

    /// <summary>Floats a gained condition (e.g. "Overheated!") above <paramref name="world"/>; does not block.</summary>
    public void ShowCondition(Vector2 world, string text) => Float(world, text, ConditionColor, ResourceTextLift * 2);

    /// <summary>
    /// Floats a resource change (e.g. "−2 Heat") above <paramref name="world"/>, higher than damage numbers so both read,
    /// colored by pool; <paramref name="row"/> 1 puts it one line higher (two changes on one unit at once). Does not
    /// block.
    /// </summary>
    public void ShowResource(Vector2 world, string text, PoolKind pool, int delta, int row = 0)
    {
        var color = pool switch
        {
            PoolKind.Heat => HeatColor,
            PoolKind.Kinetic => KineticColor,
            PoolKind.Catalyst or PoolKind.Solvent or PoolKind.Precipitate => ComponentColor,
            _ => ManaColor,
        };
        Float(world, text, color, ResourceTextLift * (1 + row));
    }

    /// <summary>Plays the effect for <paramref name="visualId"/> between two world points and waits for impact.</summary>
    public Task PlayEffectAsync(string visualId, Vector2 fromWorld, Vector2 toWorld) =>
        PlayEffectAsync(CreateEffect(visualId), fromWorld, toWorld);

    /// <summary>Instantiates the effect for <paramref name="visualId"/> without playing it (read its motion first).</summary>
    public IAbilityEffect CreateEffect(string visualId)
    {
        var node = Vfx.Resolve(visualId).Instantiate();
        if (node is IAbilityEffect effect)
        {
            return effect;
        }

        node.Free();
        throw new InvalidOperationException($"Effect for '{visualId}' does not implement IAbilityEffect.");
    }

    /// <summary>Adds <paramref name="effect"/> (from <see cref="CreateEffect"/>) to the layer and plays it; completes on impact.</summary>
    public async Task PlayEffectAsync(IAbilityEffect effect, Vector2 fromWorld, Vector2 toWorld)
    {
        AddChild((Node)effect);
        await effect.PlayAsync(ToLocal(fromWorld), ToLocal(toWorld));
    }

    private void Float(Vector2 world, string text, Color color, float lift = 0) =>
        FloatingText.Spawn(
            this, ToLocal(world) + new Vector2(0, -TextOffset - lift), text, color, FontSize, RiseDistance, FloatSeconds);
}
