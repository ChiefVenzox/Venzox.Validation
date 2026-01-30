namespace Venzox.Validation
{
    public interface IValidator<T>
    {
        ValidationResult Validate(T instance);
    }
}
