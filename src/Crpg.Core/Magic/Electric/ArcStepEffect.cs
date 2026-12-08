namespace Crpg.Core.Magic;

/// <summary>
/// Arc Step (Rulebook §14): the caster teleports to the free cell beside the target it picked (the command's second
/// target, <see cref="SpellMoves.Destinations"/>), with no Opportunity Attacks; the target's Charged is the cost's
/// (<see cref="SpellDefinition.SpendsTargetCondition"/>), spent, not grounded.
/// </summary>
public sealed record ArcStepEffect : SpellEffect;
