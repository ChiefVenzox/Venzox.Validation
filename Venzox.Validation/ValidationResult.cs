using System.Collections.Generic;
using System.Linq;

namespace Venzox.Validation
{
    public class ValidationResult
    {
        public bool IsValid => !Errors.Any();
        public IList<ValidationError> Errors { get; } = new List<ValidationError>();
    }
}
