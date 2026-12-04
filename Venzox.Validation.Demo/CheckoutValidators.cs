using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Venzox.Validation.Demo
{
    public class ShippingAddressValidator : Validator<ShippingAddress>
    {
        public ShippingAddressValidator()
        {
            RuleFor(a => a.City)
                .NotEmpty().WithMessage("Shipping city is required.");

            RuleFor(a => a.District)
                .NotEmpty().WithMessage("State or district is required.");

            RuleFor(a => a.ZipCode)
                .NotEmpty().WithMessage("Postal code is required.")
                .Matches(@"^\d{5}$").WithMessage("Postal code must consist of 5 digits ('{PropertyValue}' is invalid).");
        }
    }

    public class CartItemValidator : Validator<CartItem>
    {
        public CartItemValidator()
        {
            RuleFor(i => i.Sku)
                .NotEmpty().WithMessage("Product SKU is required.")
                .Matches(@"^[A-Z]{2,4}-\d{2,5}$").WithMessage("SKU must match the format 'VNZ-101'.");

            RuleFor(i => i.Quantity)
                .InclusiveBetween(1, 50).WithMessage("Item quantity must be between 1 and 50 (Attempted: {PropertyValue}).");

            RuleFor(i => i.UnitPrice)
                .GreaterThan(0m).WithMessage("Unit price must be greater than zero.");
        }
    }

    public class CheckoutRequestValidator : Validator<CheckoutRequest>
    {
        private static readonly HashSet<string> DisposableDomains = new(StringComparer.OrdinalIgnoreCase)
        {
            "tempmail.com",
            "10minutemail.com"
        };

        public CheckoutRequestValidator()
        {
            RuleFor(x => x.FullName)
                .StopOnFirstFailure()
                .NotEmpty().WithName("Full Name").WithMessage("{PropertyName} is required.")
                .Length(3, 60).WithMessage("{PropertyName} must be between 3 and 60 characters.");

            RuleFor(x => x.Email)
                .StopOnFirstFailure()
                .NotEmpty().WithMessage("Email address is required.")
                .EmailAddress().WithMessage("'{PropertyValue}' is not a valid email address.")
                .MustAsync(async (email, ct) =>
                {
                    await Task.Delay(10, ct); // Simulates an async domain blacklist / DB check
                    var atIndex = email?.IndexOf('@') ?? -1;
                    var domain = atIndex >= 0 ? email![(atIndex + 1)..] : string.Empty;
                    return !DisposableDomains.Contains(domain);
                })
                .WithErrorCode("DISPOSABLE_EMAIL")
                .WithMessage("Disposable email providers are not accepted.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required.")
                .MinLength(8).WithMessage("Password must be at least 8 characters long.");

            RuleFor(x => x.ConfirmPassword)
                .EqualTo(x => x.Password)
                .WithErrorCode("PASSWORD_MISMATCH")
                .WithMessage("Password confirmation does not match Password.");

            RuleFor(x => x.Age)
                .GreaterThanOrEqualTo(18)
                .WithMessage("You must be at least 18 years old to place an order (Attempted: {PropertyValue}).");

            // CompanyTaxNumber is required only for Corporate accounts
            When(x => x.AccountType == AccountType.Corporate, () =>
            {
                RuleFor(x => x.CompanyTaxNumber)
                    .StopOnFirstFailure()
                    .NotEmpty().WithErrorCode("TAX_REQUIRED").WithMessage("Company Tax Number is required for corporate accounts.")
                    .Matches(@"^\d{10}$").WithErrorCode("TAX_FORMAT").WithMessage("Company Tax Number must be exactly 10 digits.");
            });

            // Unrecognized promo codes emit a non-blocking Warning rather than failing validation
            RuleFor(x => x.PromoCode)
                .Must(code => string.IsNullOrEmpty(code) || code.StartsWith("VNZ-", StringComparison.OrdinalIgnoreCase))
                .WithSeverity(ValidationSeverity.Warning)
                .WithErrorCode("PROMO_UNRECOGNIZED")
                .WithMessage("Promo code '{PropertyValue}' was not recognized; checkout will proceed without discount.");

            RuleFor(x => x.Address!)
                .StopOnFirstFailure()
                .NotNull().WithMessage("Shipping address is required.")
                .SetValidator(new ShippingAddressValidator());

            RuleFor(x => x.Items)
                .NotEmpty().WithMessage("Cart must contain at least one item.");

            RuleForEach(x => x.Items)
                .SetValidator(new CartItemValidator());
        }
    }
}
