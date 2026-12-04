using System.Threading;
using System.Threading.Tasks;

namespace Venzox.Validation
{
    /// <summary>
    /// Contract for validators capable of validating instances of <typeparamref name="T"/>.
    /// </summary>
    public interface IValidator<in T>
    {
        ValidationResult Validate(T instance);

        Task<ValidationResult> ValidateAsync(T instance, CancellationToken cancellationToken = default);
    }
}
