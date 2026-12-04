using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace Venzox.Validation
{
    /// <summary>
    /// Base class for defining strongly-typed fluent validation rules for <typeparamref name="T"/>.
    /// </summary>
    public abstract class Validator<T> : IValidator<T>
    {
        private sealed class IncludedValidatorRule : Rule<T>
        {
            private readonly IValidator<T> _included;

            public IncludedValidatorRule(IValidator<T> included)
            {
                _included = included;
            }

            public override void Validate(T instance, ValidationResult result)
            {
                if (!ShouldExecuteGroup(instance))
                {
                    return;
                }

                result.Merge(_included.Validate(instance));
            }

            public override async Task ValidateAsync(
                T instance,
                ValidationResult result,
                CancellationToken cancellationToken = default)
            {
                if (!ShouldExecuteGroup(instance))
                {
                    return;
                }

                var subResult = await _included.ValidateAsync(instance, cancellationToken).ConfigureAwait(false);
                result.Merge(subResult);
            }
        }

        private readonly List<Rule<T>> _rules = new();
        private readonly Stack<Func<T, bool>> _activeConditions = new();

        /// <summary>
        /// Default cascade behavior across validators within a single property rule chain.
        /// </summary>
        public CascadeMode RuleLevelCascadeMode { get; set; } = CascadeMode.Continue;

        /// <summary>
        /// Cascade behavior across property rules at the validator level (<c>Stop</c> halts at the first invalid property).
        /// </summary>
        public CascadeMode ClassLevelCascadeMode { get; set; } = CascadeMode.Continue;

        public ValidationResult Validate(T instance)
        {
            ArgumentNullException.ThrowIfNull(instance);

            var result = new ValidationResult();
            foreach (var rule in _rules)
            {
                rule.DefaultCascadeMode = RuleLevelCascadeMode;
                rule.Validate(instance, result);

                if (!result.IsValid && ClassLevelCascadeMode == CascadeMode.Stop)
                {
                    break;
                }
            }
            return result;
        }

        public async Task<ValidationResult> ValidateAsync(
            T instance,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(instance);

            var result = new ValidationResult();
            foreach (var rule in _rules)
            {
                cancellationToken.ThrowIfCancellationRequested();
                rule.DefaultCascadeMode = RuleLevelCascadeMode;
                await rule.ValidateAsync(instance, result, cancellationToken).ConfigureAwait(false);

                if (!result.IsValid && ClassLevelCascadeMode == CascadeMode.Stop)
                {
                    break;
                }
            }
            return result;
        }

        /// <summary>
        /// Validates the instance and throws a <see cref="ValidationException"/> if validation fails.
        /// </summary>
        public void ValidateAndThrow(T instance)
        {
            var result = Validate(instance);
            if (!result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }
        }

        /// <summary>
        /// Asynchronously validates the instance and throws a <see cref="ValidationException"/> if validation fails.
        /// </summary>
        public async Task ValidateAndThrowAsync(
            T instance,
            CancellationToken cancellationToken = default)
        {
            var result = await ValidateAsync(instance, cancellationToken).ConfigureAwait(false);
            if (!result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }
        }

        /// <summary>
        /// Starts a fluent validation rule chain for the specified property expression.
        /// </summary>
        protected Rule<T, TProperty> RuleFor<TProperty>(Expression<Func<T, TProperty>> expression)
        {
            var rule = new Rule<T, TProperty>(expression);
            AttachActiveConditions(rule);
            _rules.Add(rule);
            return rule;
        }

        /// <summary>
        /// Starts a validation rule chain for every element inside a collection property.
        /// </summary>
        protected CollectionRule<T, TElement> RuleForEach<TElement>(
            Expression<Func<T, IEnumerable<TElement>?>> expression)
        {
            var rule = new CollectionRule<T, TElement>(expression);
            AttachActiveConditions(rule);
            _rules.Add(rule);
            return rule;
        }

        /// <summary>
        /// Executes all rules defined inside <paramref name="configureRules"/> only when <paramref name="predicate"/> returns <c>true</c>.
        /// </summary>
        protected void When(Func<T, bool> predicate, Action configureRules)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(configureRules);

            _activeConditions.Push(predicate);
            try
            {
                configureRules();
            }
            finally
            {
                _activeConditions.Pop();
            }
        }

        /// <summary>
        /// Executes all rules defined inside <paramref name="configureRules"/> only when <paramref name="predicate"/> returns <c>false</c>.
        /// </summary>
        protected void Unless(Func<T, bool> predicate, Action configureRules)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            When(instance => !predicate(instance), configureRules);
        }

        /// <summary>
        /// Incorporates all rules from another <see cref="IValidator{T}"/> into this validator.
        /// </summary>
        protected void Include(IValidator<T> validator)
        {
            ArgumentNullException.ThrowIfNull(validator);
            var includedRule = new IncludedValidatorRule(validator);
            AttachActiveConditions(includedRule);
            _rules.Add(includedRule);
        }

        private void AttachActiveConditions(Rule<T> rule)
        {
            foreach (var condition in _activeConditions)
            {
                rule.AddGroupCondition(condition);
            }
        }
    }
}
