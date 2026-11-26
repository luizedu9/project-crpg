namespace Crpg.Core.Abilities;

/// <summary>The d20 part of an attack: natural roll, total with bonus, and its outcome tier (Rulebook §2.2).</summary>
public sealed record AttackRoll(int NaturalRoll, int Total, RollOutcome Outcome)
{
    /// <summary>A Hit or a Critical: full effect.</summary>
    public bool Hit => Outcome >= RollOutcome.Hit;

    /// <summary>A natural 20 that kept its tier.</summary>
    public bool Critical => Outcome == RollOutcome.Critical;

    /// <summary>Half damage, reduced effects, no conditions.</summary>
    public bool Graze => Outcome == RollOutcome.Graze;

    /// <summary>Anything but a Miss: the attack has an effect.</summary>
    public bool Landed => Outcome != RollOutcome.Miss;

    /// <summary>One tier lower (Rulebook §2.2: at most one downgrade applies to an attack).</summary>
    public AttackRoll Downgraded() =>
        this with { Outcome = Outcome == RollOutcome.Miss ? RollOutcome.Miss : Outcome - 1 };
}
