using Venzox.Validation.Rules;

namespace Venzox.Validation
{
    public static class RuleExtensions
    {
        public static Rule<T, string?> NotEmpty<T>(this Rule<T, string?> rule)
        {
            rule.AddRule(new NotEmptyRule());
            return rule;
        }

        public static Rule<T, string?> EmailAddress<T>(this Rule<T, string?> rule)
        {
            rule.AddRule(new EmailRule());
            return rule;
        }
    }
}
