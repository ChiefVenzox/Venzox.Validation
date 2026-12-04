namespace Venzox.Validation
{
    /// <summary>
    /// Represents a single validation failure, warning, or informational finding.
    /// </summary>
    public class ValidationError
    {
        public string PropertyName { get; }
        public string ErrorMessage { get; }
        public string? ErrorCode { get; }
        public ValidationSeverity Severity { get; }
        public object? AttemptedValue { get; }

        public ValidationError(
            string propertyName,
            string errorMessage,
            string? errorCode = null,
            ValidationSeverity severity = ValidationSeverity.Error,
            object? attemptedValue = null)
        {
            PropertyName = propertyName;
            ErrorMessage = errorMessage;
            ErrorCode = errorCode;
            Severity = severity;
            AttemptedValue = attemptedValue;
        }

        public override string ToString() =>
            string.IsNullOrEmpty(PropertyName)
                ? ErrorMessage
                : $"{PropertyName}: {ErrorMessage}";
    }
}
