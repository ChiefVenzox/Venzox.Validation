using System;
using System.Collections.Generic;
using System.Linq;

namespace Venzox.Validation
{
    /// <summary>
    /// Encapsulates the outcome of validating an object instance, including all errors, warnings, and info findings.
    /// </summary>
    public class ValidationResult
    {
        /// <summary>
        /// Returns <c>true</c> if there are no findings with <see cref="ValidationSeverity.Error"/>.
        /// </summary>
        public bool IsValid => !Errors.Any(e => e.Severity == ValidationSeverity.Error);

        /// <summary>
        /// All validation findings recorded during execution (Errors, Warnings, and Infos).
        /// </summary>
        public IList<ValidationError> Errors { get; } = new List<ValidationError>();

        /// <summary>
        /// Returns findings with <see cref="ValidationSeverity.Warning"/>.
        /// </summary>
        public IEnumerable<ValidationError> Warnings =>
            Errors.Where(e => e.Severity == ValidationSeverity.Warning);

        /// <summary>
        /// Returns findings with <see cref="ValidationSeverity.Info"/>.
        /// </summary>
        public IEnumerable<ValidationError> Infos =>
            Errors.Where(e => e.Severity == ValidationSeverity.Info);

        /// <summary>
        /// Groups error messages by <see cref="ValidationError.PropertyName"/>.
        /// Directly compatible with ASP.NET Core <c>Results.ValidationProblem()</c>.
        /// </summary>
        public IDictionary<string, string[]> ToDictionary()
        {
            return Errors
                .Where(e => e.Severity == ValidationSeverity.Error)
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray());
        }

        /// <summary>
        /// Merges all findings from another <see cref="ValidationResult"/> into this result, optionally prefixing property paths.
        /// </summary>
        public void Merge(ValidationResult other, string? propertyPrefix = null)
        {
            ArgumentNullException.ThrowIfNull(other);

            foreach (var error in other.Errors)
            {
                var path = string.IsNullOrEmpty(propertyPrefix)
                    ? error.PropertyName
                    : string.IsNullOrEmpty(error.PropertyName)
                        ? propertyPrefix
                        : $"{propertyPrefix}.{error.PropertyName}";

                Errors.Add(new ValidationError(
                    path,
                    error.ErrorMessage,
                    error.ErrorCode,
                    error.Severity,
                    error.AttemptedValue));
            }
        }

        public string ToString(string separator) =>
            string.Join(separator, Errors.Select(e => e.ToString()));

        public override string ToString() => ToString(Environment.NewLine);
    }
}
