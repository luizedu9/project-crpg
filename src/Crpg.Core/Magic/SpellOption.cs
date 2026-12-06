namespace Crpg.Core.Magic;

/// <summary>A named choice a spell offers at its target (<see cref="SpellOptions"/>): its id and its UI label.</summary>
public sealed record SpellOption(string Id, string Label);
