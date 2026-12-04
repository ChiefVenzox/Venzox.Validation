using System;
using System.Collections;

namespace Venzox.Validation.Rules
{
    /// <summary>
    /// Ensures that a string value is not <c>null</c>, empty, or whitespace-only.
    /// </summary>
    public class NotEmptyRule : IValidationRule<string?>
    {
        public string ErrorMessage => "This field is required.";

        public bool IsValid(string? value)
        {
            return !string.IsNullOrWhiteSpace(value);
        }
    }

    /// <summary>
    /// Ensures that strings, collections, <see cref="Guid"/> values, and general types are not null or empty.
    /// </summary>
    public sealed class NotEmptyRule<T> : IValidationRule<T>
    {
        public string ErrorMessage => "This field is required.";

        public bool IsValid(T value)
        {
            if (value is null)
            {
                return false;
            }

            if (value is string text)
            {
                return !string.IsNullOrWhiteSpace(text);
            }

            if (value is Guid guid)
            {
                return guid != Guid.Empty;
            }

            if (value is ICollection collection)
            {
                return collection.Count > 0;
            }

            if (value is IEnumerable enumerable)
            {
                var enumerator = enumerable.GetEnumerator();
                try
                {
                    return enumerator.MoveNext();
                }
                finally
                {
                    if (enumerator is IDisposable disposable)
                    {
                        disposable.Dispose();
                    }
                }
            }

            return true;
        }
    }
}
