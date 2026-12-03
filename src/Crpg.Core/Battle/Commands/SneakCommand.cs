using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// A hero outside combat enters (<paramref name="Sneaking"/> true) or leaves stealth (Rulebook §18): only in an
/// exploration encounter, from a living hero that isn't fighting. Free; nothing happens when it already is so.
/// </summary>
public sealed record SneakCommand(UnitId Unit, bool Sneaking) : ICommand;
