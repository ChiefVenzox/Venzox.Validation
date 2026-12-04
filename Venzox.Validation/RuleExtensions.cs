using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Venzox.Validation.Internal;
using Venzox.Validation.Rules;

namespace Venzox.Validation
{
    /// <summary>
    /// Type-safe fluent extension methods for configuring validation rules on <see cref="Rule{T, TProperty}"/> and <see cref="CollectionRule{T, TElement}"/>.
    /// </summary>
    public static class RuleExtensions
    {
        // =====================================================================
        // 1. General / Nullability / Emptiness Rules
        // =====================================================================

        public static Rule<T, TProperty> NotNull<T, TProperty>(this Rule<T, TProperty> rule) =>
            rule.AddRule(NotNullRule<TProperty>.Instance);

        public static Rule<T, TProperty> Null<T, TProperty>(this Rule<T, TProperty> rule) =>
            rule.AddRule(NullRule<TProperty>.Instance);

        public static Rule<T, TProperty> NotEmpty<T, TProperty>(this Rule<T, TProperty> rule) =>
            rule.AddRule(new NotEmptyRule<TProperty>());

        public static CollectionRule<T, TElement> NotEmpty<T, TElement>(this CollectionRule<T, TElement> rule) =>
            rule.AddRule(new NotEmptyRule<TElement>());

        // =====================================================================
        // 2. Equality & Cross-Property Comparisons
        // =====================================================================

        public static Rule<T, TProperty> Equal<T, TProperty>(
            this Rule<T, TProperty> rule,
            TProperty expected,
            IEqualityComparer<TProperty>? comparer = null) =>
            rule.AddRule(new EqualRule<TProperty>(expected, comparer));

        public static Rule<T, TProperty> NotEqual<T, TProperty>(
            this Rule<T, TProperty> rule,
            TProperty comparisonValue,
            IEqualityComparer<TProperty>? comparer = null) =>
            rule.AddRule(new NotEqualRule<TProperty>(comparisonValue, comparer));

        /// <summary>
        /// Requires the property value to match another property on the same instance (e.g. <c>ConfirmPassword == Password</c>).
        /// </summary>
        public static Rule<T, TProperty> EqualTo<T, TProperty>(
            this Rule<T, TProperty> rule,
            Expression<Func<T, TProperty>> otherPropertyExpression,
            IEqualityComparer<TProperty>? comparer = null)
        {
            ArgumentNullException.ThrowIfNull(otherPropertyExpression);
            var otherGetter = otherPropertyExpression.Compile();
            var otherName = ExpressionHelper.GetPropertyPath(otherPropertyExpression);
            var eq = comparer ?? EqualityComparer<TProperty>.Default;

            return rule.AddContextualRule(
                (instance, value) => eq.Equals(value, otherGetter(instance)),
                $"'{{PropertyName}}' must match '{otherName}'.",
                "EqualTo");
        }

        /// <summary>
        /// Requires the property value to differ from another property on the same instance.
        /// </summary>
        public static Rule<T, TProperty> NotEqualTo<T, TProperty>(
            this Rule<T, TProperty> rule,
            Expression<Func<T, TProperty>> otherPropertyExpression,
            IEqualityComparer<TProperty>? comparer = null)
        {
            ArgumentNullException.ThrowIfNull(otherPropertyExpression);
            var otherGetter = otherPropertyExpression.Compile();
            var otherName = ExpressionHelper.GetPropertyPath(otherPropertyExpression);
            var eq = comparer ?? EqualityComparer<TProperty>.Default;

            return rule.AddContextualRule(
                (instance, value) => !eq.Equals(value, otherGetter(instance)),
                $"'{{PropertyName}}' must not equal '{otherName}'.",
                "NotEqualTo");
        }

        // =====================================================================
        // 3. Custom Predicate & Asynchronous Rules
        // =====================================================================

        public static Rule<T, TProperty> Must<T, TProperty>(
            this Rule<T, TProperty> rule,
            Func<TProperty, bool> predicate) =>
            rule.AddRule(new PredicateRule<TProperty>(predicate));

        public static Rule<T, TProperty> Must<T, TProperty>(
            this Rule<T, TProperty> rule,
            Func<T, TProperty, bool> predicate) =>
            rule.AddContextualRule(
                predicate,
                "'{PropertyName}' did not satisfy the specified condition.",
                "Predicate");

        public static Rule<T, TProperty> MustAsync<T, TProperty>(
            this Rule<T, TProperty> rule,
            Func<TProperty, CancellationToken, Task<bool>> asyncPredicate)
        {
            ArgumentNullException.ThrowIfNull(asyncPredicate);
            return rule.AddAsyncRule(
                (_, value, ct) => asyncPredicate(value, ct),
                "'{PropertyName}' did not satisfy the specified asynchronous condition.",
                "AsyncPredicate");
        }

        public static Rule<T, TProperty> MustAsync<T, TProperty>(
            this Rule<T, TProperty> rule,
            Func<T, TProperty, CancellationToken, Task<bool>> asyncPredicate) =>
            rule.AddAsyncRule(
                asyncPredicate,
                "'{PropertyName}' did not satisfy the specified asynchronous condition.",
                "AsyncPredicate");

        // =====================================================================
        // 4. Numeric & IComparable Comparison Rules (Value & Nullable Structs)
        // =====================================================================

        public static Rule<T, TProperty> GreaterThan<T, TProperty>(
            this Rule<T, TProperty> rule,
            TProperty threshold)
            where TProperty : IComparable<TProperty> =>
            rule.AddRule(new GreaterThanRule<TProperty>(threshold));

        public static Rule<T, TProperty?> GreaterThan<T, TProperty>(
            this Rule<T, TProperty?> rule,
            TProperty threshold)
            where TProperty : struct, IComparable<TProperty> =>
            rule.AddContextualRule(
                (_, value) => !value.HasValue || value.Value.CompareTo(threshold) > 0,
                $"'{{PropertyName}}' must be greater than '{threshold}'.",
                "GreaterThan");

        public static Rule<T, TProperty> GreaterThan<T, TProperty>(
            this Rule<T, TProperty> rule,
            Expression<Func<T, TProperty>> otherPropertyExpression)
            where TProperty : IComparable<TProperty>
        {
            ArgumentNullException.ThrowIfNull(otherPropertyExpression);
            var otherGetter = otherPropertyExpression.Compile();
            var otherName = ExpressionHelper.GetPropertyPath(otherPropertyExpression);

            return rule.AddContextualRule(
                (instance, value) => value is null || value.CompareTo(otherGetter(instance)) > 0,
                $"'{{PropertyName}}' must be greater than '{otherName}'.",
                "GreaterThan");
        }

        public static Rule<T, TProperty> GreaterThanOrEqualTo<T, TProperty>(
            this Rule<T, TProperty> rule,
            TProperty threshold)
            where TProperty : IComparable<TProperty> =>
            rule.AddRule(new GreaterThanOrEqualRule<TProperty>(threshold));

        public static Rule<T, TProperty?> GreaterThanOrEqualTo<T, TProperty>(
            this Rule<T, TProperty?> rule,
            TProperty threshold)
            where TProperty : struct, IComparable<TProperty> =>
            rule.AddContextualRule(
                (_, value) => !value.HasValue || value.Value.CompareTo(threshold) >= 0,
                $"'{{PropertyName}}' must be greater than or equal to '{threshold}'.",
                "GreaterThanOrEqual");

        public static Rule<T, TProperty> LessThan<T, TProperty>(
            this Rule<T, TProperty> rule,
            TProperty threshold)
            where TProperty : IComparable<TProperty> =>
            rule.AddRule(new LessThanRule<TProperty>(threshold));

        public static Rule<T, TProperty?> LessThan<T, TProperty>(
            this Rule<T, TProperty?> rule,
            TProperty threshold)
            where TProperty : struct, IComparable<TProperty> =>
            rule.AddContextualRule(
                (_, value) => !value.HasValue || value.Value.CompareTo(threshold) < 0,
                $"'{{PropertyName}}' must be less than '{threshold}'.",
                "LessThan");

        public static Rule<T, TProperty> LessThanOrEqualTo<T, TProperty>(
            this Rule<T, TProperty> rule,
            TProperty threshold)
            where TProperty : IComparable<TProperty> =>
            rule.AddRule(new LessThanOrEqualRule<TProperty>(threshold));

        public static Rule<T, TProperty?> LessThanOrEqualTo<T, TProperty>(
            this Rule<T, TProperty?> rule,
            TProperty threshold)
            where TProperty : struct, IComparable<TProperty> =>
            rule.AddContextualRule(
                (_, value) => !value.HasValue || value.Value.CompareTo(threshold) <= 0,
                $"'{{PropertyName}}' must be less than or equal to '{threshold}'.",
                "LessThanOrEqual");

        public static Rule<T, TProperty> InclusiveBetween<T, TProperty>(
            this Rule<T, TProperty> rule,
            TProperty from,
            TProperty to)
            where TProperty : IComparable<TProperty> =>
            rule.AddRule(new InclusiveBetweenRule<TProperty>(from, to));

        public static Rule<T, TProperty?> InclusiveBetween<T, TProperty>(
            this Rule<T, TProperty?> rule,
            TProperty from,
            TProperty to)
            where TProperty : struct, IComparable<TProperty>
        {
            if (to.CompareTo(from) < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(to), "'to' must be greater than or equal to 'from'.");
            }

            return rule.AddContextualRule(
                (_, value) => !value.HasValue || (value.Value.CompareTo(from) >= 0 && value.Value.CompareTo(to) <= 0),
                $"'{{PropertyName}}' must be between '{from}' and '{to}' (inclusive).",
                "InclusiveBetween");
        }

        public static Rule<T, TProperty> ExclusiveBetween<T, TProperty>(
            this Rule<T, TProperty> rule,
            TProperty from,
            TProperty to)
            where TProperty : IComparable<TProperty> =>
            rule.AddRule(new ExclusiveBetweenRule<TProperty>(from, to));

        // =====================================================================
        // 5. Collection Count & Nested Child Validator Rules
        // =====================================================================

        public static Rule<T, TCollection> MinCount<T, TCollection>(
            this Rule<T, TCollection> rule,
            int minCount)
            where TCollection : IEnumerable?
        {
            var inner = new MinCountRule(minCount);
            return rule.AddContextualRule(
                (_, value) => inner.IsValid(value),
                inner.ErrorMessage,
                "MinCount");
        }

        public static Rule<T, TCollection> MaxCount<T, TCollection>(
            this Rule<T, TCollection> rule,
            int maxCount)
            where TCollection : IEnumerable?
        {
            var inner = new MaxCountRule(maxCount);
            return rule.AddContextualRule(
                (_, value) => inner.IsValid(value),
                inner.ErrorMessage,
                "MaxCount");
        }

        /// <summary>
        /// Validates a nested object using the supplied child <see cref="IValidator{T}"/> and merges errors with a <c>Parent.Child</c> prefix.
        /// </summary>
        public static Rule<T, TProperty> SetValidator<T, TProperty>(
            this Rule<T, TProperty> rule,
            IValidator<TProperty> validator) =>
            rule.AddValidator(validator);

        // =====================================================================
        // 6. String Rules (Supports both string and string? without warnings)
        // =====================================================================
#nullable disable
        public static Rule<T, string> EmailAddress<T>(this Rule<T, string> rule) =>
            rule.AddRule(new EmailRule());

        public static Rule<T, string> MinLength<T>(this Rule<T, string> rule, int minLength) =>
            rule.AddRule(new MinLengthRule(minLength));

        public static Rule<T, string> MaxLength<T>(this Rule<T, string> rule, int maxLength) =>
            rule.AddRule(new MaxLengthRule(maxLength));

        public static Rule<T, string> ExactLength<T>(this Rule<T, string> rule, int length) =>
            rule.AddRule(new ExactLengthRule(length));

        public static Rule<T, string> Length<T>(this Rule<T, string> rule, int min, int max) =>
            rule.AddRule(new LengthRangeRule(min, max));

        public static Rule<T, string> Matches<T>(this Rule<T, string> rule, string pattern) =>
            rule.AddRule(new RegexRule(pattern));

        public static Rule<T, string> Matches<T>(this Rule<T, string> rule, Regex regex) =>
            rule.AddRule(new RegexRule(regex));

        public static Rule<T, string> Url<T>(this Rule<T, string> rule) =>
            rule.AddRule(new UrlRule());
#nullable restore
    }
}
