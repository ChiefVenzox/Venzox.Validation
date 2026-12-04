namespace Venzox.Validation
{
    /// <summary>
    /// Indicates the severity of a validation finding.
    /// Only <see cref="Error"/> findings cause <see cref="ValidationResult.IsValid"/> to evaluate to <c>false</c>.
    /// </summary>
    public enum ValidationSeverity
    {
        Error = 0,
        Warning = 1,
        Info = 2
    }
}
