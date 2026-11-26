namespace Crpg.Core.Dice;

/// <summary>Source of all randomness in the rules (Rulebook §2.1).</summary>
public interface IDiceRoller
{
    /// <summary>Rolls one die and returns a value in <c>1..sides</c>.</summary>
    int Roll(int sides);
}
