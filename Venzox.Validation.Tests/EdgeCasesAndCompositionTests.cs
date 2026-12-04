using System.Collections.Generic;

namespace Venzox.Validation.Tests
{
    public class EdgeCasesAndCompositionTests
    {
        private sealed class Location
        {
            public string? Country { get; set; }
        }

        private sealed class Profile
        {
            public string? Bio { get; set; }
            public bool IsPublic { get; set; }
            public Location? Location { get; set; }
            public List<string> Skills { get; set; } = new();
        }

        private sealed class BaseProfileValidator : Validator<Profile>
        {
            public BaseProfileValidator()
            {
                RuleFor(p => p.Bio).NotEmpty().When(p => p.IsPublic);
            }
        }

        private sealed class FullProfileValidator : Validator<Profile>
        {
            public FullProfileValidator()
            {
                Include(new BaseProfileValidator());

                // Safely evaluates nested path p => p.Location!.Country even when Location is null
                RuleFor(p => p.Location!.Country)
                    .NotEmpty()
                    .Unless(p => !p.IsPublic);

                RuleForEach(p => p.Skills)
                    .Where(s => s != "skip")
                    .NotEmpty()
                    .Must(s => s.Length >= 2, "Skill '{PropertyValue}' must be at least 2 characters long.");
            }
        }

        [Fact]
        public void NullIntermediateObject_InNestedMemberExpression_ShouldNotThrowNullReferenceException()
        {
            var validator = new FullProfileValidator();
            var profile = new Profile
            {
                IsPublic = true,
                Bio = "Backend Developer",
                Location = null,
                Skills = new List<string> { "C#", "skip", "a" }
            };

            var result = validator.Validate(profile);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == "Location.Country");
            Assert.Contains(result.Errors, e => e.PropertyName == "Skills[2]");
            Assert.DoesNotContain(result.Errors, e => e.PropertyName == "Skills[1]");
        }

        [Fact]
        public void ClassLevelCascadeStop_ShouldStopValidatorAtFirstFailingRule()
        {
            var validator = new FastFailValidator();
            var profile = new Profile { Bio = "", Skills = new List<string>() };

            var result = validator.Validate(profile);

            Assert.False(result.IsValid);
            Assert.Single(result.Errors);
            Assert.Equal("Bio", result.Errors[0].PropertyName);
        }

        private sealed class FastFailValidator : Validator<Profile>
        {
            public FastFailValidator()
            {
                ClassLevelCascadeMode = CascadeMode.Stop;

                RuleFor(p => p.Bio).NotEmpty();
                RuleFor(p => p.Skills).NotEmpty();
            }
        }

        [Fact]
        public void ApplyConditionToCurrentValidator_ShouldOnlyAffectLastRuleInChain()
        {
            var validator = new CurrentConditionValidator();

            // IsPublic is false -> only MinLength(20) is skipped; NotEmpty() still runs
            var emptyPrivate = new Profile { IsPublic = false, Bio = "" };
            var res1 = validator.Validate(emptyPrivate);
            Assert.False(res1.IsValid);
            Assert.Single(res1.Errors);

            var shortPrivate = new Profile { IsPublic = false, Bio = "Short bio" };
            var res2 = validator.Validate(shortPrivate);
            Assert.True(res2.IsValid);
        }

        private sealed class CurrentConditionValidator : Validator<Profile>
        {
            public CurrentConditionValidator()
            {
                RuleFor(p => p.Bio)
                    .NotEmpty()
                    .MinLength(20).When(p => p.IsPublic, ApplyConditionTo.CurrentValidator);
            }
        }
    }
}
