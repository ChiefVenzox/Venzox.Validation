using System;
using System.Collections.Generic;
using System.Linq;

namespace Venzox.Validation
{
    /// <summary>
    /// Exception thrown by <c>ValidateAndThrow</c> when validation fails.
    /// </summary>
    public class ValidationException : Exception
    {
        public IReadOnlyList<ValidationError> Errors { get; }

        public ValidationException(IEnumerable<ValidationError> errors)
            : base(BuildMessage(errors))
        {
            Errors = errors.ToList().AsReadOnly();
        }

        public ValidationException(string message, IEnumerable<ValidationError> errors)
            : base(message)
        {
            Errors = errors.ToList().AsReadOnly();
        }

        private static string BuildMessage(IEnumerable<ValidationError> errors)
        {
            var list = errors.ToList();
            if (list.Count == 0)
            {
                return "Validation failed.";
            }

            var lines = list.Select(e => $" -- {e.PropertyName}: {e.ErrorMessage} (Severity: {e.Severity})");
            return $"Validation failed:{Environment.NewLine}{string.Join(Environment.NewLine, lines)}";
        }
    }
}
