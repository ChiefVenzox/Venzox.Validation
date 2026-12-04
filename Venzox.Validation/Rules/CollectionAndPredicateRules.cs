using System;
using System.Collections;

namespace Venzox.Validation.Rules
{
    /// <summary>
    /// Ensures a collection contains at least the specified number of elements.
    /// </summary>
    public sealed class MinCountRule : IValidationRule<IEnumerable?>
    {
        public int MinCount { get; }
        public string ErrorMessage => $"'{Placeholder}' must contain at least {MinCount} item(s).";
        private const string Placeholder = "{PropertyName}";

        public MinCountRule(int minCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(minCount);
            MinCount = minCount;
        }

        public bool IsValid(IEnumerable? value)
        {
            if (value is null)
            {
                return true;
            }

            if (value is ICollection collection)
            {
                return collection.Count >= MinCount;
            }

            int count = 0;
            var enumerator = value.GetEnumerator();
            try
            {
                while (enumerator.MoveNext())
                {
                    count++;
                    if (count >= MinCount)
                    {
                        return true;
                    }
                }
            }
            finally
            {
                if (enumerator is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }

            return count >= MinCount;
        }
    }

    /// <summary>
    /// Ensures a collection contains no more than the specified number of elements.
    /// </summary>
    public sealed class MaxCountRule : IValidationRule<IEnumerable?>
    {
        public int MaxCount { get; }
        public string ErrorMessage => $"'{Placeholder}' must contain at most {MaxCount} item(s).";
        private const string Placeholder = "{PropertyName}";

        public MaxCountRule(int maxCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(maxCount);
            MaxCount = maxCount;
        }

        public bool IsValid(IEnumerable? value)
        {
            if (value is null)
            {
                return true;
            }

            if (value is ICollection collection)
            {
                return collection.Count <= MaxCount;
            }

            int count = 0;
            var enumerator = value.GetEnumerator();
            try
            {
                while (enumerator.MoveNext())
                {
                    count++;
                    if (count > MaxCount)
                    {
                        return false;
                    }
                }
            }
            finally
            {
                if (enumerator is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }

            return true;
        }
    }

    public sealed class PredicateRule<T> : IValidationRule<T>
    {
        private readonly Func<T, bool> _predicate;
        public string ErrorMessage { get; }

        public PredicateRule(Func<T, bool> predicate, string errorMessage = "'{PropertyName}' did not satisfy the specified condition.")
        {
            ArgumentNullException.ThrowIfNull(predicate);
            _predicate = predicate;
            ErrorMessage = errorMessage;
        }

        public bool IsValid(T value) => _predicate(value);
    }
}
