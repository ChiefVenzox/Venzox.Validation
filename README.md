# Venzox.Validation

**Venzox.Validation** is a lightweight, zero-dependency, **Expression-Tree** powered fluent object validation library for **.NET 10**.

---

## Architecture Overview

`Venzox.Validation` separates validation rules from domain models and `[DataAnnotations]` attributes by expressing them as strongly-typed, composable `Validator<T>` classes.

The engine is built around **5 core architectural pillars**:

1. **Expression-Tree Property Selection (`RuleFor(x => x.Email)`)**  
   Using `Expression<Func<T, TProperty>>` provides compile-time type safety and full IntelliSense while automatically extracting dotted member paths (`"Email"`, `"Address.ZipCode"`) without magic strings. Property getters are compiled and cached once when the validator is instantiated.
2. **Type-Erased Rule Pipeline (`Rule<T>` & `Rule<T, TProperty>`)**  
   Because a model contains properties of different types (`string`, `int`, `decimal`, `Address`, `List<CartItem>`), the abstract `Rule<T>` base class enables `Validator<T>` to hold and execute heterogeneous `Rule<T, TProperty>` and `CollectionRule<T, TElement>` chains in a single list.
3. **Contravariant Rule Contract (`IValidationRule<in T>`)**  
   Declaring `in T` contravariance allows rules written for base types (such as `IValidationRule<object?>` or `IValidationRule<Animal>`) to validate derived property types directly without wrapper allocations.
4. **Type-Constrained Fluent Extensions (`RuleExtensions`)**  
   Fluent methods appear only on compatible property types: `.EmailAddress()` and `.MaxLength()` target strings, `.GreaterThan()` and `.InclusiveBetween()` target `IComparable<T>` values (including `Nullable<T>`), and `.MinCount()` targets collections.
5. **Non-Throwing Result Aggregation (`ValidationResult`)**  
   Rather than throwing on the first invalid property, validation collects all findings with `Error`, `Warning`, or `Info` severities. Results convert directly to ASP.NET Core `ValidationProblemDetails` dictionaries via `ToDictionary()`, or throw on demand via `ValidateAndThrow()`.

---

## Quick Start

### 1. Define Your Domain Models

```csharp
public class CheckoutRequest
{
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
    public int Age { get; set; }
    public AccountType AccountType { get; set; }
    public string? CompanyTaxNumber { get; set; }
    public ShippingAddress? Address { get; set; }
    public List<CartItem> Items { get; set; } = new();
}
```

### 2. Create a `Validator<T>`

```csharp
using Venzox.Validation;

public class CheckoutRequestValidator : Validator<CheckoutRequest>
{
    public CheckoutRequestValidator()
    {
        RuleFor(x => x.FullName)
            .StopOnFirstFailure()
            .NotEmpty().WithName("Full Name").WithMessage("{PropertyName} is required.")
            .Length(3, 60);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress().WithMessage("'{PropertyValue}' is not a valid email address.");

        RuleFor(x => x.Password).NotEmpty().MinLength(8);

        // Cross-property comparison
        RuleFor(x => x.ConfirmPassword)
            .EqualTo(x => x.Password)
            .WithMessage("Passwords do not match.");

        RuleFor(x => x.Age).GreaterThanOrEqualTo(18);

        // Conditional rule block
        When(x => x.AccountType == AccountType.Corporate, () =>
        {
            RuleFor(x => x.CompanyTaxNumber)
                .NotEmpty()
                .Matches(@"^\d{10}$").WithMessage("Tax number must be 10 digits.");
        });

        // Nested child validator -> "Address.City", "Address.ZipCode"
        RuleFor(x => x.Address!)
            .NotNull()
            .SetValidator(new ShippingAddressValidator());

        // Collection element validation -> "Items[0].Sku", "Items[1].Quantity"
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).SetValidator(new CartItemValidator());
    }
}
```

### 3. Validate Instances

```csharp
var validator = new CheckoutRequestValidator();
ValidationResult result = await validator.ValidateAsync(request);

if (!result.IsValid)
{
    // Ready for ASP.NET Core Results.ValidationProblem(errorsByProperty)
    IDictionary<string, string[]> errorsByProperty = result.ToDictionary();

    foreach (var error in result.Errors)
    {
        Console.WriteLine($"[{error.Severity}] {error.PropertyName}: {error.ErrorMessage}");
    }
}
```

---

## Built-In Rules & Modifiers

| Category | Fluent Methods |
| :--- | :--- |
| **General & Nullability** | `.NotNull()`, `.Null()`, `.NotEmpty()`, `.Equal(val)`, `.NotEqual(val)` |
| **Cross-Property** | `.EqualTo(x => x.Other)`, `.NotEqualTo(x => x.Other)`, `.GreaterThan(x => x.Start)` |
| **Strings** | `.EmailAddress()`, `.MinLength(n)`, `.MaxLength(n)`, `.Length(min, max)`, `.ExactLength(n)`, `.Matches(regex)`, `.Url()` |
| **Numbers & `IComparable`** | `.GreaterThan(v)`, `.GreaterThanOrEqualTo(v)`, `.LessThan(v)`, `.LessThanOrEqualTo(v)`, `.InclusiveBetween(a, b)`, `.ExclusiveBetween(a, b)` |
| **Collections & Nested** | `.MinCount(n)`, `.MaxCount(n)`, `.SetValidator(validator)`, `RuleForEach(x => x.Items)` |
| **Custom & Async** | `.Must(val => ...)`, `.Must((model, val) => ...)`, `.MustAsync(async (val, ct) => ...)` |
| **Rule Modifiers** | `.WithMessage(...)`, `.WithName(...)`, `.WithErrorCode(...)`, `.WithSeverity(...)`, `.When(...)`, `.Unless(...)`, `.Cascade(...)`, `.StopOnFirstFailure()` |
| **Composition & Discovery** | `Include(otherValidator)`, `ValidatorRegistry.FromAssemblyContaining<T>()` |

---

## Build, Test & Run Demo

```bash
# Build the solution
dotnet build

# Run the xUnit test suite
dotnet test

# Run the console showcase application
dotnet run --project Venzox.Validation.Demo/Venzox.Validation.Demo.csproj
```