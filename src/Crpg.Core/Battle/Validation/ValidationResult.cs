namespace Crpg.Core.Battle.Validation;

/// <summary>Outcome of validating a command: valid, or the first rule it broke.</summary>
public readonly record struct ValidationResult(ValidationReason Reason)
{
    /// <summary>A valid result.</summary>
    public static ValidationResult Ok => new(ValidationReason.None);

    /// <summary>True when no rule was broken.</summary>
    public bool IsValid => Reason == ValidationReason.None;

    /// <summary>An invalid result for <paramref name="reason"/>.</summary>
    public static ValidationResult Fail(ValidationReason reason) => new(reason);
}
