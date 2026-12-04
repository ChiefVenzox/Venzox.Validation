using System;
using System.Text.RegularExpressions;

namespace Venzox.Validation.Rules
{
    public sealed class RegexRule : IValidationRule<string?>
    {
        private readonly Regex _regex;

        public string Pattern { get; }
        public string ErrorMessage => "'{PropertyName}' is not in the correct format.";

        public RegexRule(string pattern, RegexOptions options = RegexOptions.Compiled | RegexOptions.CultureInvariant)
        {
            ArgumentException.ThrowIfNullOrEmpty(pattern);
            Pattern = pattern;
            _regex = new Regex(pattern, options, TimeSpan.FromSeconds(2));
        }

        public RegexRule(Regex regex)
        {
            ArgumentNullException.ThrowIfNull(regex);
            _regex = regex;
            Pattern = regex.ToString();
        }

        public bool IsValid(string? value) =>
            string.IsNullOrEmpty(value) || _regex.IsMatch(value);
    }

    public sealed class UrlRule : IValidationRule<string?>
    {
        public string ErrorMessage => "'{PropertyName}' must be a valid HTTP or HTTPS URL.";

        public bool IsValid(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return true;
            }

            return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
