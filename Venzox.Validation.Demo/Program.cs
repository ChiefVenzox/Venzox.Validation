using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Venzox.Validation.Demo
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            PrintBanner();

            // =========================================================================
            // SCENARIO 1: Original PersonValidator (100% Backward Compatible)
            // =========================================================================
            PrintSection("1. BASELINE — Original PersonValidator");

            var person = new Person
            {
                Name = "",
                Email = "invalid-email"
            };

            var personValidator = new PersonValidator();
            var personResult = personValidator.Validate(person);
            PrintResult("Person (Invalid Input)", personResult);

            // =========================================================================
            // SCENARIO 2: Full Checkout Showcase (Nested, Collection, Conditional & Async)
            // =========================================================================
            PrintSection("2. FULL SHOWCASE — Nested Object, Collection, Conditional & Cross-Property Rules");

            var registry = ValidatorRegistry.FromAssemblyContaining<Program>();
            var checkoutValidator = registry.GetRequiredValidator<CheckoutRequest>();

            var invalidCheckout = new CheckoutRequest
            {
                FullName = "Al",
                Email = "buyer@tempmail.com",
                Password = "SecretPassword123",
                ConfirmPassword = "DifferentPassword999",
                Age = 16,
                AccountType = AccountType.Corporate,
                CompanyTaxNumber = "12345", // Fails 10-digit corporate tax rule
                PromoCode = "SUMMER2024",
                Address = new ShippingAddress
                {
                    City = "Seattle",
                    District = "",
                    ZipCode = "98A"
                },
                Items = new List<CartItem>
                {
                    new() { Sku = "VNZ-101", ProductName = "Mechanical Keyboard", Quantity = 1, UnitPrice = 149.00m },
                    new() { Sku = "invalid_sku", ProductName = "USB-C Cable", Quantity = 0, UnitPrice = -10.00m }
                }
            };

            var invalidResult = await checkoutValidator.ValidateAsync(invalidCheckout);
            PrintResult("CheckoutRequest (Corporate — Multiple Violations)", invalidResult);

            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("  [Web API / ValidationProblemDetails Compatible ToDictionary() JSON]:");
            Console.ResetColor();
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
            Console.WriteLine(JsonSerializer.Serialize(invalidResult.ToDictionary(), jsonOptions));
            Console.WriteLine();

            // =========================================================================
            // SCENARIO 3: Conditional Skipping (When) & Non-Blocking Warning Severity
            // =========================================================================
            PrintSection("3. CONDITIONAL RULES (When) & NON-BLOCKING WARNINGS (Severity.Warning)");

            var validWithWarning = new CheckoutRequest
            {
                FullName = "Alex Mercer",
                Email = "alex@venzox.dev",
                Password = "StrongPassword!2026",
                ConfirmPassword = "StrongPassword!2026",
                Age = 28,
                AccountType = AccountType.Individual, // Individual -> CompanyTaxNumber rules are automatically skipped!
                CompanyTaxNumber = null,
                PromoCode = "OLD50", // Unrecognized promo -> produces a Warning, while IsValid remains TRUE!
                Address = new ShippingAddress
                {
                    City = "Austin",
                    District = "Downtown",
                    ZipCode = "78701"
                },
                Items = new List<CartItem>
                {
                    new() { Sku = "VNZ-500", ProductName = "NVMe SSD 2TB", Quantity = 2, UnitPrice = 189.99m }
                }
            };

            var validResult = await checkoutValidator.ValidateAsync(validWithWarning);
            PrintResult("CheckoutRequest (Individual Customer — Valid + 1 Warning)", validResult);
        }

        private static void PrintBanner()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔════════════════════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                     VENZOX.VALIDATION — FLUENT ENGINE                     ║");
            Console.WriteLine("║        Expression-Tree • Contravariant Rules • Zero Dependencies          ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════════════════════════╝");
            Console.ResetColor();
            Console.WriteLine();
        }

        private static void PrintSection(string title)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"── {title} ");
            Console.ResetColor();
        }

        private static void PrintResult(string label, ValidationResult result)
        {
            Console.Write($"  Model: {label} -> Status: ");
            if (result.IsValid)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("VALID (IsValid = true)");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"INVALID (IsValid = false, {result.Errors.Count} finding(s))");
            }
            Console.ResetColor();

            foreach (var issue in result.Errors)
            {
                var (prefix, color) = issue.Severity switch
                {
                    ValidationSeverity.Error => ("✖ ERROR  ", ConsoleColor.Red),
                    ValidationSeverity.Warning => ("⚠ WARNING", ConsoleColor.DarkYellow),
                    _ => ("ℹ INFO   ", ConsoleColor.Blue)
                };

                Console.ForegroundColor = color;
                var codeTag = string.IsNullOrEmpty(issue.ErrorCode) ? "" : $" [{issue.ErrorCode}]";
                Console.WriteLine($"    {prefix} | {issue.PropertyName,-22} | {issue.ErrorMessage}{codeTag}");
                Console.ResetColor();
            }

            Console.WriteLine();
        }
    }
}
