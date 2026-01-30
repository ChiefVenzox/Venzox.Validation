using System.Text.RegularExpressions;

namespace Venzox.Validation.Rules
{
    public class EmailRule : IValidationRule<string?>
    {
        public string ErrorMessage => "Invalid email address.";

        public bool IsValid(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return true; 
            }

            return Regex.IsMatch(value, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }
    }
}
