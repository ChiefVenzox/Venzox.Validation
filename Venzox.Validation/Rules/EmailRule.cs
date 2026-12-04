using System.Text.RegularExpressions;

namespace Venzox.Validation.Rules
{
    /// <summary>
    /// Validates email address syntax. Returns <c>true</c> when <c>null</c> or empty
    /// (chain <c>.NotEmpty().EmailAddress()</c> together when the field is required).
    /// </summary>
    public partial class EmailRule : IValidationRule<string?>
    {
        [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant)]
        private static partial Regex EmailPattern();

        public string ErrorMessage => "Invalid email address.";

        public bool IsValid(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return true;
            }

            return EmailPattern().IsMatch(value);
        }
    }
}
