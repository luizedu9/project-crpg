using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>What a visual needs to know about its unit: the body node it moves, the faction and a short label.</summary>
public sealed record UnitVisualSetup(Node2D Body, Faction Faction, string Label);
