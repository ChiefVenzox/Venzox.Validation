namespace Venzox.Validation
{
    /// <summary>
    /// Contract for an atomic validation rule operating on a single value.
    /// Because <typeparamref name="T"/> is contravariant (<c>in T</c>), rules written for base types
    /// (such as <c>IValidationRule&lt;object?&gt;</c>) can be applied directly to derived property types.
    /// </summary>
    public interface IValidationRule<in T>
    {
        string ErrorMessage { get; }
        bool IsValid(T value);
    }
}
