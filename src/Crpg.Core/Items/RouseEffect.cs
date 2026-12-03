namespace Crpg.Core.Items;

/// <summary>
/// Gets an Unconscious hero of the user's party up with <c>RulesConfig.GetUpHp</c> (Rousing Draught, Rulebook §3.3, §8.4):
/// the item's only effect, used on that hero (<c>UseItemCommand.Target</c>) and only outside combat.
/// </summary>
public sealed record RouseEffect : ConsumableEffect;
