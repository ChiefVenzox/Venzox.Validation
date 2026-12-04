using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Venzox.Validation.Rules;

namespace Venzox.Validation.Tests
{
    public class FluentPipelineAndArchitectureTests
    {
        // --- Contravariance (IValidationRule<in T>) Test Domain ---
        private class Animal
        {
            public string Name { get; set; } = string.Empty;
        }

        private sealed class Dog : Animal
        {
            public string Breed { get; set; } = string.Empty;
        }

        private sealed class NamedAnimalRule : IValidationRule<Animal>
        {
            public string ErrorMessage => "Animal must have a non-empty Name.";
            public bool IsValid(Animal value) => !string.IsNullOrWhiteSpace(value.Name);
        }

        private sealed class Household
        {
            public Dog Pet { get; set; } = new();
        }

        private sealed class HouseholdValidator : Validator<Household>
        {
            public HouseholdValidator()
            {
                // IValidationRule<Animal> assigns directly to IValidationRule<Dog> via contravariance (in T)
                RuleFor(h => h.Pet)
                    .AddRule(NotNullRule.Instance)
                    .AddRule(new NamedAnimalRule());
            }
        }

        [Fact]
        public void ContravariantValidationRule_ShouldAcceptBaseTypeRuleOnDerivedProperty()
        {
            var validator = new HouseholdValidator();
            var invalid = new Household { Pet = new Dog { Name = "   ", Breed = "Shepherd" } };

            var result = validator.Validate(invalid);

            Assert.False(result.IsValid);
            Assert.Single(result.Errors);
            Assert.Equal("Pet", result.Errors[0].PropertyName);
            Assert.Equal("Animal must have a non-empty Name.", result.Errors[0].ErrorMessage);
        }

        // --- Nested Validators, RuleForEach, Conditions, Severity & Cascade Domain ---
        private sealed class Address
        {
            public string? City { get; set; }
            public string? ZipCode { get; set; }
        }

        private sealed class OrderLine
        {
            public string? Sku { get; set; }
            public int Quantity { get; set; }
        }

        private sealed class Order
        {
            public string? CustomerEmail { get; set; }
            public bool IsCorporate { get; set; }
            public string? TaxNumber { get; set; }
            public string? CouponCode { get; set; }
            public Address? ShippingAddress { get; set; }
            public List<OrderLine> Lines { get; set; } = new();
        }

        private sealed class AddressValidator : Validator<Address>
        {
            public AddressValidator()
            {
                RuleFor(a => a.City).NotEmpty().WithMessage("City is required.");
                RuleFor(a => a.ZipCode).NotEmpty().ExactLength(5);
            }
        }

        private sealed class OrderLineValidator : Validator<OrderLine>
        {
            public OrderLineValidator()
            {
                RuleFor(l => l.Sku).NotEmpty();
                RuleFor(l => l.Quantity).GreaterThan(0);
            }
        }

        private sealed class OrderValidator : Validator<Order>
        {
            public OrderValidator()
            {
                RuleFor(o => o.CustomerEmail)
                    .StopOnFirstFailure()
                    .NotEmpty().WithName("Customer Email").WithMessage("{PropertyName} must not be empty.")
                    .EmailAddress().WithMessage("'{PropertyValue}' is not a valid email.");

                When(o => o.IsCorporate, () =>
                {
                    RuleFor(o => o.TaxNumber)
                        .NotEmpty().WithErrorCode("CORP_TAX_REQ")
                        .ExactLength(10).WithErrorCode("CORP_TAX_LEN");
                });

                // Warning severity keeps IsValid == true while surfacing in Warnings
                RuleFor(o => o.CouponCode)
                    .Must(code => string.IsNullOrEmpty(code) || code.StartsWith("VNZ", StringComparison.Ordinal))
                    .WithSeverity(ValidationSeverity.Warning)
                    .WithMessage("Coupon code does not start with 'VNZ'; discount may not apply.");

                RuleFor(o => o.ShippingAddress!)
                    .NotNull().WithMessage("Shipping address is required.")
                    .SetValidator(new AddressValidator());

                RuleForEach(o => o.Lines)
                    .SetValidator(new OrderLineValidator());
            }
        }

        [Fact]
        public void NestedAndCollectionValidators_ShouldProduceDottedAndIndexedPropertyPaths()
        {
            var validator = new OrderValidator();
            var order = new Order
            {
                CustomerEmail = "bad-email",
                IsCorporate = true,
                TaxNumber = "123",
                ShippingAddress = new Address { City = "", ZipCode = "34" },
                Lines = new List<OrderLine>
                {
                    new() { Sku = "KB-01", Quantity = 2 },
                    new() { Sku = "", Quantity = 0 }
                }
            };

            var result = validator.Validate(order);
            var dict = result.ToDictionary();

            Assert.False(result.IsValid);
            Assert.Contains("CustomerEmail", dict.Keys);
            Assert.Equal("'bad-email' is not a valid email.", dict["CustomerEmail"][0]);
            Assert.Contains("TaxNumber", dict.Keys);
            Assert.Contains("ShippingAddress.City", dict.Keys);
            Assert.Contains("ShippingAddress.ZipCode", dict.Keys);
            Assert.Contains("Lines[1].Sku", dict.Keys);
            Assert.Contains("Lines[1].Quantity", dict.Keys);
            Assert.DoesNotContain("Lines[0].Sku", dict.Keys);
        }

        [Fact]
        public void StopOnFirstFailure_And_WhenCondition_And_WarningSeverity_ShouldBehaveAccurately()
        {
            var validator = new OrderValidator();
            var order = new Order
            {
                CustomerEmail = "user@venzox.dev",
                IsCorporate = false, // Skips TaxNumber rules
                TaxNumber = "",
                CouponCode = "OLD50", // Emits Warning, keeps IsValid == true
                ShippingAddress = new Address { City = "Boston", ZipCode = "02108" },
                Lines = new List<OrderLine> { new() { Sku = "KB-01", Quantity = 1 } }
            };

            var result = validator.Validate(order);

            Assert.True(result.IsValid);
            Assert.Single(result.Warnings);
            Assert.Empty(result.ToDictionary());
        }

        [Fact]
        public async Task AsyncValidation_And_ValidateAndThrow_ShouldWorkEndToEnd()
        {
            var reservedUsernames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "admin",
                "chiefvenzox"
            };

            var validator = new InlineAsyncUserValidator(reservedUsernames);

            var takenResult = await validator.ValidateAsync("ChiefVenzox");
            Assert.False(takenResult.IsValid);
            Assert.Equal("Username is already taken.", takenResult.Errors[0].ErrorMessage);

            var availableResult = await validator.ValidateAsync("new_developer");
            Assert.True(availableResult.IsValid);

            await Assert.ThrowsAsync<ValidationException>(
                () => validator.ValidateAndThrowAsync("admin"));
        }

        private sealed class InlineAsyncUserValidator : Validator<string>
        {
            public InlineAsyncUserValidator(ISet<string> reserved)
            {
                RuleFor(u => u)
                    .NotEmpty()
                    .MustAsync(async (username, ct) =>
                    {
                        await Task.Delay(5, ct);
                        return !reserved.Contains(username);
                    })
                    .WithMessage("Username is already taken.");
            }
        }

        [Fact]
        public void ValidatorRegistry_ShouldDiscoverValidatorsInAssembly()
        {
            var registry = ValidatorRegistry.FromAssemblyContaining<FluentPipelineAndArchitectureTests>();

            var householdValidator = registry.GetRequiredValidator<Household>();
            var addressValidator = registry.GetRequiredValidator<Address>();

            Assert.NotNull(householdValidator);
            Assert.NotNull(addressValidator);
        }
    }
}
