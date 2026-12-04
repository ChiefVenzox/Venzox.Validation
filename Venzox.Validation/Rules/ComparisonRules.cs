using System;
using System.Collections.Generic;

namespace Venzox.Validation.Rules
{
    public sealed class EqualRule<T> : IValidationRule<T>
    {
        private readonly T _expected;
        private readonly IEqualityComparer<T> _comparer;

        public string ErrorMessage => $"'{Placeholder}' must equal '{_expected}'.";
        private const string Placeholder = "{PropertyName}";

        public EqualRule(T expected, IEqualityComparer<T>? comparer = null)
        {
            _expected = expected;
            _comparer = comparer ?? EqualityComparer<T>.Default;
        }

        public bool IsValid(T value) => _comparer.Equals(value, _expected);
    }

    public sealed class NotEqualRule<T> : IValidationRule<T>
    {
        private readonly T _comparisonValue;
        private readonly IEqualityComparer<T> _comparer;

        public string ErrorMessage => $"'{Placeholder}' must not equal '{_comparisonValue}'.";
        private const string Placeholder = "{PropertyName}";

        public NotEqualRule(T comparisonValue, IEqualityComparer<T>? comparer = null)
        {
            _comparisonValue = comparisonValue;
            _comparer = comparer ?? EqualityComparer<T>.Default;
        }

        public bool IsValid(T value) => !_comparer.Equals(value, _comparisonValue);
    }

    public sealed class GreaterThanRule<T> : IValidationRule<T> where T : IComparable<T>
    {
        public T Threshold { get; }
        public string ErrorMessage => $"'{Placeholder}' must be greater than '{Threshold}'.";
        private const string Placeholder = "{PropertyName}";

        public GreaterThanRule(T threshold) => Threshold = threshold;

        public bool IsValid(T value) => value is null || value.CompareTo(Threshold) > 0;
    }

    public sealed class GreaterThanOrEqualRule<T> : IValidationRule<T> where T : IComparable<T>
    {
        public T Threshold { get; }
        public string ErrorMessage => $"'{Placeholder}' must be greater than or equal to '{Threshold}'.";
        private const string Placeholder = "{PropertyName}";

        public GreaterThanOrEqualRule(T threshold) => Threshold = threshold;

        public bool IsValid(T value) => value is null || value.CompareTo(Threshold) >= 0;
    }

    public sealed class LessThanRule<T> : IValidationRule<T> where T : IComparable<T>
    {
        public T Threshold { get; }
        public string ErrorMessage => $"'{Placeholder}' must be less than '{Threshold}'.";
        private const string Placeholder = "{PropertyName}";

        public LessThanRule(T threshold) => Threshold = threshold;

        public bool IsValid(T value) => value is null || value.CompareTo(Threshold) < 0;
    }

    public sealed class LessThanOrEqualRule<T> : IValidationRule<T> where T : IComparable<T>
    {
        public T Threshold { get; }
        public string ErrorMessage => $"'{Placeholder}' must be less than or equal to '{Threshold}'.";
        private const string Placeholder = "{PropertyName}";

        public LessThanOrEqualRule(T threshold) => Threshold = threshold;

        public bool IsValid(T value) => value is null || value.CompareTo(Threshold) <= 0;
    }

    public sealed class InclusiveBetweenRule<T> : IValidationRule<T> where T : IComparable<T>
    {
        public T From { get; }
        public T To { get; }
        public string ErrorMessage => $"'{Placeholder}' must be between '{From}' and '{To}' (inclusive).";
        private const string Placeholder = "{PropertyName}";

        public InclusiveBetweenRule(T from, T to)
        {
            if (to.CompareTo(from) < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(to), "'to' must be greater than or equal to 'from'.");
            }

            From = from;
            To = to;
        }

        public bool IsValid(T value) =>
            value is null || (value.CompareTo(From) >= 0 && value.CompareTo(To) <= 0);
    }

    public sealed class ExclusiveBetweenRule<T> : IValidationRule<T> where T : IComparable<T>
    {
        public T From { get; }
        public T To { get; }
        public string ErrorMessage => $"'{Placeholder}' must be exclusively between '{From}' and '{To}'.";
        private const string Placeholder = "{PropertyName}";

        public ExclusiveBetweenRule(T from, T to)
        {
            if (to.CompareTo(from) <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(to), "'to' must be strictly greater than 'from'.");
            }

            From = from;
            To = to;
        }

        public bool IsValid(T value) =>
            value is null || (value.CompareTo(From) > 0 && value.CompareTo(To) < 0);
    }
}
