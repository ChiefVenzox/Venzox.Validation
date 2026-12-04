using System;

namespace Venzox.Validation.Rules
{
    public sealed class MinLengthRule : IValidationRule<string?>
    {
        public int MinLength { get; }
        public string ErrorMessage => $"'{PropertyPlaceholder}' must be at least {MinLength} characters long.";
        private const string PropertyPlaceholder = "{PropertyName}";

        public MinLengthRule(int minLength)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(minLength);
            MinLength = minLength;
        }

        public bool IsValid(string? value) => value is null || value.Length >= MinLength;
    }

    public sealed class MaxLengthRule : IValidationRule<string?>
    {
        public int MaxLength { get; }
        public string ErrorMessage => $"'{PropertyPlaceholder}' must be at most {MaxLength} characters long.";
        private const string PropertyPlaceholder = "{PropertyName}";

        public MaxLengthRule(int maxLength)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(maxLength);
            MaxLength = maxLength;
        }

        public bool IsValid(string? value) => value is null || value.Length <= MaxLength;
    }

    public sealed class ExactLengthRule : IValidationRule<string?>
    {
        public int Length { get; }
        public string ErrorMessage => $"'{PropertyPlaceholder}' must be exactly {Length} characters long.";
        private const string PropertyPlaceholder = "{PropertyName}";

        public ExactLengthRule(int length)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(length);
            Length = length;
        }

        public bool IsValid(string? value) => value is null || value.Length == Length;
    }

    public sealed class LengthRangeRule : IValidationRule<string?>
    {
        public int Min { get; }
        public int Max { get; }
        public string ErrorMessage => $"'{PropertyPlaceholder}' must be between {Min} and {Max} characters long.";
        private const string PropertyPlaceholder = "{PropertyName}";

        public LengthRangeRule(int min, int max)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(min);
            if (max < min)
            {
                throw new ArgumentOutOfRangeException(nameof(max), "Max length cannot be less than min length.");
            }

            Min = min;
            Max = max;
        }

        public bool IsValid(string? value) =>
            value is null || (value.Length >= Min && value.Length <= Max);
    }
}
