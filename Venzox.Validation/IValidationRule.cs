namespace Venzox.Validation
{
    public interface IValidationRule<in T>
    {
        string ErrorMessage { get; }
        bool IsValid(T value);
    }
}
