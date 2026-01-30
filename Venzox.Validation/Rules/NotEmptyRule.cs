namespace Venzox.Validation.Rules
{
    public class NotEmptyRule : IValidationRule<string?>
    {
        public string ErrorMessage => "This field is required.";

        public bool IsValid(string? value)
        {
            return !string.IsNullOrEmpty(value);
        }
    }
}
