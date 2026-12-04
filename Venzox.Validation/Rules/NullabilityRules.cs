namespace Venzox.Validation.Rules
{
    /// <summary>
    /// Ensures that a reference-type value is not <c>null</c>.
    /// Because <see cref="IValidationRule{T}"/> is contravariant (<c>in T</c>),
    /// a single <c>IValidationRule&lt;object?&gt;</c> instance can validate any reference type directly.
    /// </summary>
    public sealed class NotNullRule : IValidationRule<object?>
    {
        public static readonly NotNullRule Instance = new();

        public string ErrorMessage => "'{PropertyName}' must not be null.";

        public bool IsValid(object? value) => value is not null;
    }

    /// <summary>
    /// Ensures that a reference or <c>Nullable&lt;T&gt;</c> value is not <c>null</c>.
    /// </summary>
    public sealed class NotNullRule<T> : IValidationRule<T>
    {
        public static readonly NotNullRule<T> Instance = new();

        public string ErrorMessage => "'{PropertyName}' must not be null.";

        public bool IsValid(T value) => value is not null;
    }

    /// <summary>
    /// Requires the value to be <c>null</c>.
    /// </summary>
    public sealed class NullRule<T> : IValidationRule<T>
    {
        public static readonly NullRule<T> Instance = new();

        public string ErrorMessage => "'{PropertyName}' must be null.";

        public bool IsValid(T value) => value is null;
    }
}
