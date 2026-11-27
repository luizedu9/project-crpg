namespace Crpg.Core.Magic;

/// <summary><paramref name="Count"/> of the Reagent item <paramref name="ItemId"/> a Chemistry spell spends (Rulebook §8.5).</summary>
public sealed record ReagentCost(string ItemId, int Count);
