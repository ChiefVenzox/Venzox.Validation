using System;
using System.Collections.Generic;

namespace Venzox.Validation.Tests
{
    public class BuiltInRulesTests
    {
        private sealed class SampleModel
        {
            public string NonNullCode { get; set; } = string.Empty;
            public string? Email { get; set; }
            public string? Website { get; set; }
            public string? Password { get; set; }
            public string? ConfirmPassword { get; set; }
            public int Age { get; set; }
            public int? OptionalScore { get; set; }
            public decimal Price { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
            public Guid TrackingId { get; set; }
            public IReadOnlyList<string> Tags { get; set; } = Array.Empty<string>();
        }

        private sealed class SampleModelValidator : Validator<SampleModel>
        {
            public SampleModelValidator()
            {
                RuleFor(x => x.NonNullCode).NotEmpty().Length(3, 8).Matches(@"^[A-Z0-9]+$");
                RuleFor(x => x.Email).NotEmpty().EmailAddress();
                RuleFor(x => x.Website).Url();
                RuleFor(x => x.Password).NotEmpty().MinLength(8);
                RuleFor(x => x.ConfirmPassword).EqualTo(x => x.Password);
                RuleFor(x => x.Age).InclusiveBetween(18, 99);
                RuleFor(x => x.OptionalScore).GreaterThanOrEqualTo(0).LessThanOrEqualTo(100);
                RuleFor(x => x.Price).GreaterThan(0m);
                RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate);
                RuleFor(x => x.TrackingId).NotEmpty();
                RuleFor(x => x.Tags).NotEmpty().MinCount(1).MaxCount(3);
            }
        }

        [Fact]
        public void ValidModel_ShouldPassAllBuiltInRules()
        {
            var validator = new SampleModelValidator();
            var model = new SampleModel
            {
                NonNullCode = "VNZ2026",
                Email = "chief@venzox.dev",
                Website = "https://venzox.dev",
                Password = "StrongPassword123",
                ConfirmPassword = "StrongPassword123",
                Age = 27,
                OptionalScore = null, // Nullable optional value passes when null
                Price = 149.90m,
                StartDate = new DateTime(2026, 1, 1),
                EndDate = new DateTime(2026, 1, 10),
                TrackingId = Guid.NewGuid(),
                Tags = new[] { "dotnet", "validation" }
            };

            var result = validator.Validate(model);

            Assert.True(result.IsValid);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void InvalidStringAndFormatFields_ShouldReportExpectedErrors()
        {
            var validator = new SampleModelValidator();
            var model = new SampleModel
            {
                NonNullCode = "ab", // Length < 3 AND lowercase fails regex
                Email = "not-an-email",
                Website = "ftp://invalid-scheme.org",
                Password = "short",
                ConfirmPassword = "mismatch-password",
                Age = 25,
                Price = 10m,
                StartDate = new DateTime(2026, 1, 1),
                EndDate = new DateTime(2026, 1, 2),
                TrackingId = Guid.NewGuid(),
                Tags = new[] { "ok" }
            };

            var result = validator.Validate(model);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == "NonNullCode" && e.ErrorCode == "LengthRange");
            Assert.Contains(result.Errors, e => e.PropertyName == "NonNullCode" && e.ErrorCode == "Regex");
            Assert.Contains(result.Errors, e => e.PropertyName == "Email" && e.ErrorMessage == "Invalid email address.");
            Assert.Contains(result.Errors, e => e.PropertyName == "Website" && e.ErrorCode == "Url");
            Assert.Contains(result.Errors, e => e.PropertyName == "Password" && e.ErrorCode == "MinLength");
            Assert.Contains(result.Errors, e => e.PropertyName == "ConfirmPassword" && e.ErrorCode == "EqualTo");
        }

        [Fact]
        public void NumericCollectionAndGuidRules_ShouldDetectBoundaryViolations()
        {
            var validator = new SampleModelValidator();
            var model = new SampleModel
            {
                NonNullCode = "ABC1",
                Email = "a@b.co",
                Password = "Password123",
                ConfirmPassword = "Password123",
                Age = 16,
                OptionalScore = 120,
                Price = 0m,
                StartDate = new DateTime(2026, 5, 10),
                EndDate = new DateTime(2026, 5, 10), // Not strictly greater
                TrackingId = Guid.Empty,
                Tags = new[] { "1", "2", "3", "4" } // Exceeds MaxCount(3)
            };

            var result = validator.Validate(model);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == "Age");
            Assert.Contains(result.Errors, e => e.PropertyName == "OptionalScore");
            Assert.Contains(result.Errors, e => e.PropertyName == "Price");
            Assert.Contains(result.Errors, e => e.PropertyName == "EndDate");
            Assert.Contains(result.Errors, e => e.PropertyName == "TrackingId");
            Assert.Contains(result.Errors, e => e.PropertyName == "Tags" && e.ErrorCode == "MaxCount");
        }
    }
}
