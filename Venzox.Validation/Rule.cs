using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Venzox.Validation.Internal;

namespace Venzox.Validation
{
    /// <summary>
    /// Type-erased base rule class enabling <see cref="Validator{T}"/> to store heterogeneous property rules in a single collection.
    /// </summary>
    public abstract class Rule<T>
    {
        private readonly List<Func<T, bool>> _groupConditions = new();

        internal CascadeMode DefaultCascadeMode { get; set; } = CascadeMode.Continue;
        protected CascadeMode? CascadeModeOverride { get; set; }
        protected CascadeMode EffectiveCascadeMode => CascadeModeOverride ?? DefaultCascadeMode;

        internal void AddGroupCondition(Func<T, bool> condition)
        {
            ArgumentNullException.ThrowIfNull(condition);
            _groupConditions.Add(condition);
        }

        protected bool ShouldExecuteGroup(T instance) =>
            _groupConditions.All(condition => condition(instance));

        public abstract void Validate(T instance, ValidationResult result);

        public virtual Task ValidateAsync(
            T instance,
            ValidationResult result,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Validate(instance, result);
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Represents a strongly-typed fluent validation chain targeting a specific property (<typeparamref name="TProperty"/>).
    /// </summary>
    public class Rule<T, TProperty> : Rule<T>
    {
        private sealed class RuleComponent
        {
            public Func<T, TProperty, bool>? SyncPredicate { get; init; }
            public Func<T, TProperty, CancellationToken, Task<bool>>? AsyncPredicate { get; init; }
            public Func<T, TProperty, CancellationToken, Task<ValidationResult?>>? ChildValidator { get; init; }
            public Func<T, TProperty, ValidationResult?>? SyncChildValidator { get; init; }

            public string DefaultMessage { get; init; } = "Validation failed.";
            public Func<T, TProperty, string>? CustomMessageFactory { get; set; }
            public string? ErrorCode { get; set; }
            public ValidationSeverity Severity { get; set; } = ValidationSeverity.Error;
            public List<Func<T, bool>> Conditions { get; } = new();

            public bool ShouldExecute(T instance) => Conditions.All(c => c(instance));

            public string ResolveMessage(T instance, TProperty value, string displayName)
            {
                var raw = CustomMessageFactory is not null
                    ? CustomMessageFactory(instance, value)
                    : DefaultMessage;
                return MessageFormatter.Format(raw, displayName, value);
            }
        }

        private readonly Expression<Func<T, TProperty>> _propertyExpression;
        private readonly Func<T, TProperty> _propertyGetter;
        private readonly string _propertyName;
        private string? _displayName;
        private readonly List<RuleComponent> _components = new();

        public string PropertyName => _propertyName;
        public string DisplayName => _displayName ?? _propertyName;

        public Rule(Expression<Func<T, TProperty>> propertyExpression)
        {
            ArgumentNullException.ThrowIfNull(propertyExpression);
            _propertyExpression = propertyExpression;
            // Compile the expression tree once upon rule construction rather than on every Validate call.
            _propertyGetter = propertyExpression.Compile();
            _propertyName = ExpressionHelper.GetPropertyPath(propertyExpression);
        }

        public override void Validate(T instance, ValidationResult result)
        {
            if (!ShouldExecuteGroup(instance))
            {
                return;
            }

            var propertyValue = SafeGetValue(instance);

            foreach (var component in _components)
            {
                if (!component.ShouldExecute(instance))
                {
                    continue;
                }

                bool failed = false;

                if (component.SyncChildValidator is not null)
                {
                    var childResult = component.SyncChildValidator(instance, propertyValue);
                    if (childResult is not null && !childResult.IsValid)
                    {
                        result.Merge(childResult, _propertyName);
                        failed = true;
                    }
                    else if (childResult is not null && childResult.Errors.Count > 0)
                    {
                        result.Merge(childResult, _propertyName);
                    }
                }
                else if (component.SyncPredicate is not null)
                {
                    if (!component.SyncPredicate(instance, propertyValue))
                    {
                        AppendError(result, component, instance, propertyValue);
                        failed = true;
                    }
                }
                else if (component.AsyncPredicate is not null)
                {
                    if (!component.AsyncPredicate(instance, propertyValue, CancellationToken.None).GetAwaiter().GetResult())
                    {
                        AppendError(result, component, instance, propertyValue);
                        failed = true;
                    }
                }

                if (failed && EffectiveCascadeMode == CascadeMode.Stop)
                {
                    break;
                }
            }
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

            var propertyValue = SafeGetValue(instance);

            foreach (var component in _components)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!component.ShouldExecute(instance))
                {
                    continue;
                }

                bool failed = false;

                if (component.ChildValidator is not null)
                {
                    var childResult = await component.ChildValidator(instance, propertyValue, cancellationToken)
                        .ConfigureAwait(false);
                    if (childResult is not null && !childResult.IsValid)
                    {
                        result.Merge(childResult, _propertyName);
                        failed = true;
                    }
                    else if (childResult is not null && childResult.Errors.Count > 0)
                    {
                        result.Merge(childResult, _propertyName);
                    }
                }
                else if (component.AsyncPredicate is not null)
                {
                    if (!await component.AsyncPredicate(instance, propertyValue, cancellationToken).ConfigureAwait(false))
                    {
                        AppendError(result, component, instance, propertyValue);
                        failed = true;
                    }
                }
                else if (component.SyncPredicate is not null)
                {
                    if (!component.SyncPredicate(instance, propertyValue))
                    {
                        AppendError(result, component, instance, propertyValue);
                        failed = true;
                    }
                }

                if (failed && EffectiveCascadeMode == CascadeMode.Stop)
                {
                    break;
                }
            }
        }

        /// <summary>
        /// Appends an <see cref="IValidationRule{T}"/> implementation to the current rule chain.
        /// </summary>
        public Rule<T, TProperty> AddRule(IValidationRule<TProperty> validationRule)
        {
            ArgumentNullException.ThrowIfNull(validationRule);

            var defaultCode = DeriveErrorCode(validationRule.GetType().Name);
            _components.Add(new RuleComponent
            {
                SyncPredicate = (_, value) => validationRule.IsValid(value),
                DefaultMessage = validationRule.ErrorMessage,
                ErrorCode = defaultCode
            });
            return this;
        }

        internal Rule<T, TProperty> AddContextualRule(
            Func<T, TProperty, bool> predicate,
            string defaultMessage,
            string? errorCode = null)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            _components.Add(new RuleComponent
            {
                SyncPredicate = predicate,
                DefaultMessage = defaultMessage,
                ErrorCode = errorCode
            });
            return this;
        }

        internal Rule<T, TProperty> AddAsyncRule(
            Func<T, TProperty, CancellationToken, Task<bool>> asyncPredicate,
            string defaultMessage,
            string? errorCode = null)
        {
            ArgumentNullException.ThrowIfNull(asyncPredicate);
            _components.Add(new RuleComponent
            {
                AsyncPredicate = asyncPredicate,
                DefaultMessage = defaultMessage,
                ErrorCode = errorCode
            });
            return this;
        }

        internal Rule<T, TProperty> AddValidator(IValidator<TProperty> validator)
        {
            ArgumentNullException.ThrowIfNull(validator);
            _components.Add(new RuleComponent
            {
                SyncChildValidator = (_, value) => value is null ? null : validator.Validate(value),
                ChildValidator = async (_, value, ct) =>
                    value is null ? null : await validator.ValidateAsync(value, ct).ConfigureAwait(false),
                ErrorCode = "ChildValidator"
            });
            return this;
        }

        /// <summary>
        /// Overrides the error message for the most recently added validation rule.
        /// Supports <c>{PropertyName}</c> and <c>{PropertyValue}</c> placeholders.
        /// </summary>
        public Rule<T, TProperty> WithMessage(string errorMessage)
        {
            ArgumentException.ThrowIfNullOrEmpty(errorMessage);
            EnsureLastComponent().CustomMessageFactory = (_, _) => errorMessage;
            return this;
        }

        /// <summary>
        /// Dynamically generates the error message for the most recently added rule from the root instance.
        /// </summary>
        public Rule<T, TProperty> WithMessage(Func<T, string> messageFactory)
        {
            ArgumentNullException.ThrowIfNull(messageFactory);
            EnsureLastComponent().CustomMessageFactory = (instance, _) => messageFactory(instance);
            return this;
        }

        /// <summary>
        /// Dynamically generates the error message for the most recently added rule from both the root instance and property value.
        /// </summary>
        public Rule<T, TProperty> WithMessage(Func<T, TProperty, string> messageFactory)
        {
            ArgumentNullException.ThrowIfNull(messageFactory);
            EnsureLastComponent().CustomMessageFactory = messageFactory;
            return this;
        }

        /// <summary>
        /// Overrides the display name substituted for <c>{PropertyName}</c> in error messages.
        /// </summary>
        public Rule<T, TProperty> WithName(string displayName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
            _displayName = displayName;
            return this;
        }

        /// <summary>
        /// Assigns a custom error code to the most recently added validation rule.
        /// </summary>
        public Rule<T, TProperty> WithErrorCode(string errorCode)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
            EnsureLastComponent().ErrorCode = errorCode;
            return this;
        }

        /// <summary>
        /// Sets the <see cref="ValidationSeverity"/> (Error, Warning, or Info) for the most recently added validation rule.
        /// </summary>
        public Rule<T, TProperty> WithSeverity(ValidationSeverity severity)
        {
            EnsureLastComponent().Severity = severity;
            return this;
        }

        /// <summary>
        /// Configures the cascade mode (Continue or Stop) for this property rule chain.
        /// </summary>
        public Rule<T, TProperty> Cascade(CascadeMode cascadeMode)
        {
            CascadeModeOverride = cascadeMode;
            return this;
        }

        /// <summary>
        /// Stops evaluating subsequent validators on this property as soon as the first failure occurs.
        /// </summary>
        public Rule<T, TProperty> StopOnFirstFailure() => Cascade(CascadeMode.Stop);

        /// <summary>
        /// Executes the rule(s) only when the specified predicate returns <c>true</c>.
        /// </summary>
        public Rule<T, TProperty> When(
            Func<T, bool> predicate,
            ApplyConditionTo applyConditionTo = ApplyConditionTo.AllValidators)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            if (applyConditionTo == ApplyConditionTo.CurrentValidator)
            {
                EnsureLastComponent().Conditions.Add(predicate);
            }
            else
            {
                foreach (var component in _components)
                {
                    component.Conditions.Add(predicate);
                }
            }

            return this;
        }

        /// <summary>
        /// Executes the rule(s) only when the specified predicate returns <c>false</c>.
        /// </summary>
        public Rule<T, TProperty> Unless(
            Func<T, bool> predicate,
            ApplyConditionTo applyConditionTo = ApplyConditionTo.AllValidators)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return When(instance => !predicate(instance), applyConditionTo);
        }

        private TProperty SafeGetValue(T instance)
        {
            try
            {
                return _propertyGetter(instance);
            }
            catch (NullReferenceException)
            {
                // Safely return default when an intermediate navigation object in a nested path (e.g. x => x.Address.City) is null.
                return default!;
            }
        }

        private void AppendError(
            ValidationResult result,
            RuleComponent component,
            T instance,
            TProperty propertyValue)
        {
            var message = component.ResolveMessage(instance, propertyValue, DisplayName);
            result.Errors.Add(new ValidationError(
                _propertyName,
                message,
                component.ErrorCode,
                component.Severity,
                propertyValue));
        }

        private RuleComponent EnsureLastComponent()
        {
            if (_components.Count == 0)
            {
                throw new InvalidOperationException(
                    $"No validation rules have been added to '{_propertyName}' yet. Call NotEmpty(), Must(), etc. before applying modifiers.");
            }

            return _components[^1];
        }

        private static string DeriveErrorCode(string typeName)
        {
            var tickIndex = typeName.IndexOf('`');
            if (tickIndex > 0)
            {
                typeName = typeName[..tickIndex];
            }

            return typeName.EndsWith("Rule", StringComparison.Ordinal) && typeName.Length > 4
                ? typeName[..^4]
                : typeName;
        }
    }

    /// <summary>
    /// Validates each element of a collection property using indexed property paths (e.g. <c>Items[0].Name</c>).
    /// </summary>
    public class CollectionRule<T, TElement> : Rule<T>
    {
        private sealed class ElementStep
        {
            public Func<T, TElement, bool>? SyncPredicate { get; init; }
            public IValidator<TElement>? ChildValidator { get; init; }
            public string DefaultMessage { get; init; } = "Collection element is invalid.";
            public string? CustomMessage { get; set; }
            public string? ErrorCode { get; set; }
            public ValidationSeverity Severity { get; set; } = ValidationSeverity.Error;
        }

        private readonly Func<T, IEnumerable<TElement>?> _collectionGetter;
        private readonly string _propertyName;
        private Func<TElement, bool>? _elementFilter;
        private readonly List<Func<T, bool>> _conditions = new();
        private readonly List<ElementStep> _steps = new();

        public CollectionRule(Expression<Func<T, IEnumerable<TElement>?>> collectionExpression)
        {
            ArgumentNullException.ThrowIfNull(collectionExpression);
            _collectionGetter = collectionExpression.Compile();
            _propertyName = ExpressionHelper.GetPropertyPath(collectionExpression);
        }

        /// <summary>
        /// Filters which collection elements should be validated.
        /// </summary>
        public CollectionRule<T, TElement> Where(Func<TElement, bool> filter)
        {
            ArgumentNullException.ThrowIfNull(filter);
            _elementFilter = filter;
            return this;
        }

        /// <summary>
        /// Assigns a child <see cref="IValidator{T}"/> to validate every element in the collection.
        /// </summary>
        public CollectionRule<T, TElement> SetValidator(IValidator<TElement> validator)
        {
            ArgumentNullException.ThrowIfNull(validator);
            _steps.Add(new ElementStep
            {
                ChildValidator = validator,
                ErrorCode = "ChildValidator"
            });
            return this;
        }

        /// <summary>
        /// Applies an <see cref="IValidationRule{T}"/> to every element in the collection.
        /// </summary>
        public CollectionRule<T, TElement> AddRule(IValidationRule<TElement> validationRule)
        {
            ArgumentNullException.ThrowIfNull(validationRule);
            _steps.Add(new ElementStep
            {
                SyncPredicate = (_, element) => validationRule.IsValid(element),
                DefaultMessage = validationRule.ErrorMessage,
                ErrorCode = validationRule.GetType().Name
            });
            return this;
        }

        /// <summary>
        /// Applies a custom predicate to every element in the collection.
        /// </summary>
        public CollectionRule<T, TElement> Must(Func<TElement, bool> predicate, string errorMessage = "Invalid collection item.")
        {
            ArgumentNullException.ThrowIfNull(predicate);
            _steps.Add(new ElementStep
            {
                SyncPredicate = (_, element) => predicate(element),
                DefaultMessage = errorMessage,
                ErrorCode = "Predicate"
            });
            return this;
        }

        public CollectionRule<T, TElement> WithMessage(string errorMessage)
        {
            ArgumentException.ThrowIfNullOrEmpty(errorMessage);
            if (_steps.Count == 0)
            {
                throw new InvalidOperationException("Add an element validation rule before calling WithMessage.");
            }
            _steps[^1].CustomMessage = errorMessage;
            return this;
        }

        public CollectionRule<T, TElement> When(Func<T, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            _conditions.Add(predicate);
            return this;
        }

        public CollectionRule<T, TElement> Unless(Func<T, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            _conditions.Add(instance => !predicate(instance));
            return this;
        }

        public override void Validate(T instance, ValidationResult result)
        {
            if (!ShouldExecuteGroup(instance) || !_conditions.All(c => c(instance)))
            {
                return;
            }

            IEnumerable<TElement>? items;
            try
            {
                items = _collectionGetter(instance);
            }
            catch (NullReferenceException)
            {
                return;
            }

            if (items is null)
            {
                return;
            }

            int index = 0;
            foreach (var item in items)
            {
                var indexedPrefix = $"{_propertyName}[{index}]";
                index++;

                if (_elementFilter is not null && !_elementFilter(item))
                {
                    continue;
                }

                foreach (var step in _steps)
                {
                    if (step.ChildValidator is not null)
                    {
                        if (item is not null)
                        {
                            var childResult = step.ChildValidator.Validate(item);
                            result.Merge(childResult, indexedPrefix);
                        }
                    }
                    else if (step.SyncPredicate is not null && !step.SyncPredicate(instance, item))
                    {
                        var message = MessageFormatter.Format(
                            step.CustomMessage ?? step.DefaultMessage,
                            indexedPrefix,
                            item);
                        result.Errors.Add(new ValidationError(
                            indexedPrefix,
                            message,
                            step.ErrorCode,
                            step.Severity,
                            item));

                        if (EffectiveCascadeMode == CascadeMode.Stop)
                        {
                            break;
                        }
                    }
                }
            }
        }

        public override async Task ValidateAsync(
            T instance,
            ValidationResult result,
            CancellationToken cancellationToken = default)
        {
            if (!ShouldExecuteGroup(instance) || !_conditions.All(c => c(instance)))
            {
                return;
            }

            IEnumerable<TElement>? items;
            try
            {
                items = _collectionGetter(instance);
            }
            catch (NullReferenceException)
            {
                return;
            }

            if (items is null)
            {
                return;
            }

            int index = 0;
            foreach (var item in items)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var indexedPrefix = $"{_propertyName}[{index}]";
                index++;

                if (_elementFilter is not null && !_elementFilter(item))
                {
                    continue;
                }

                foreach (var step in _steps)
                {
                    if (step.ChildValidator is not null)
                    {
                        if (item is not null)
                        {
                            var childResult = await step.ChildValidator
                                .ValidateAsync(item, cancellationToken)
                                .ConfigureAwait(false);
                            result.Merge(childResult, indexedPrefix);
                        }
                    }
                    else if (step.SyncPredicate is not null && !step.SyncPredicate(instance, item))
                    {
                        var message = MessageFormatter.Format(
                            step.CustomMessage ?? step.DefaultMessage,
                            indexedPrefix,
                            item);
                        result.Errors.Add(new ValidationError(
                            indexedPrefix,
                            message,
                            step.ErrorCode,
                            step.Severity,
                            item));

                        if (EffectiveCascadeMode == CascadeMode.Stop)
                        {
                            break;
                        }
                    }
                }
            }
        }
    }
}
