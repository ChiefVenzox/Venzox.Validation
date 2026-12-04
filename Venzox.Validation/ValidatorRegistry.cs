using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Venzox.Validation
{
    /// <summary>
    /// Discovers and resolves <see cref="IValidator{T}"/> implementations from assemblies without external DI dependencies.
    /// </summary>
    public sealed class ValidatorRegistry
    {
        private readonly ConcurrentDictionary<Type, Func<object>> _factories = new();

        /// <summary>
        /// Registers a validator type for <typeparamref name="TModel"/>.
        /// </summary>
        public ValidatorRegistry Register<TModel, TValidator>()
            where TValidator : IValidator<TModel>, new()
        {
            _factories[typeof(TModel)] = () => new TValidator();
            return this;
        }

        /// <summary>
        /// Registers a pre-built validator instance for <typeparamref name="TModel"/>.
        /// </summary>
        public ValidatorRegistry Register<TModel>(IValidator<TModel> validator)
        {
            ArgumentNullException.ThrowIfNull(validator);
            _factories[typeof(TModel)] = () => validator;
            return this;
        }

        /// <summary>
        /// Scans the given <see cref="Assembly"/> for concrete <see cref="IValidator{T}"/> implementations with parameterless constructors.
        /// </summary>
        public ValidatorRegistry RegisterValidatorsFromAssembly(Assembly assembly)
        {
            ArgumentNullException.ThrowIfNull(assembly);

            var validatorTypes = assembly
                .GetTypes()
                .Where(t => !t.IsAbstract && !t.IsInterface && t.GetConstructor(Type.EmptyTypes) is not null);

            foreach (var implementationType in validatorTypes)
            {
                var validatorInterfaces = implementationType
                    .GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IValidator<>));

                foreach (var validatorInterface in validatorInterfaces)
                {
                    var modelType = validatorInterface.GetGenericArguments()[0];
                    var capturedType = implementationType;
                    _factories[modelType] = () => Activator.CreateInstance(capturedType)!;
                }
            }

            return this;
        }

        /// <summary>
        /// Creates a <see cref="ValidatorRegistry"/> populated with all validators found in the assembly containing <typeparamref name="TMarker"/>.
        /// </summary>
        public static ValidatorRegistry FromAssemblyContaining<TMarker>() =>
            new ValidatorRegistry().RegisterValidatorsFromAssembly(typeof(TMarker).Assembly);

        /// <summary>
        /// Resolves a registered validator for <typeparamref name="TModel"/>, or returns <c>null</c> if none is registered.
        /// </summary>
        public IValidator<TModel>? GetValidator<TModel>() =>
            _factories.TryGetValue(typeof(TModel), out var factory)
                ? (IValidator<TModel>)factory()
                : null;

        /// <summary>
        /// Resolves a registered validator for <typeparamref name="TModel"/>, or throws an <see cref="InvalidOperationException"/> if none is found.
        /// </summary>
        public IValidator<TModel> GetRequiredValidator<TModel>() =>
            GetValidator<TModel>()
            ?? throw new InvalidOperationException($"No IValidator<{typeof(TModel).Name}> is registered for model type '{typeof(TModel).Name}'.");

        /// <summary>
        /// Returns all model types that currently have registered validators.
        /// </summary>
        public IReadOnlyCollection<Type> RegisteredModelTypes => _factories.Keys.ToList().AsReadOnly();
    }
}
