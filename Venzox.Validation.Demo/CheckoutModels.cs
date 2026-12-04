using System.Collections.Generic;

namespace Venzox.Validation.Demo
{
    public enum AccountType
    {
        Individual = 0,
        Corporate = 1
    }

    public class ShippingAddress
    {
        public string? City { get; set; }
        public string? District { get; set; }
        public string? ZipCode { get; set; }
    }

    public class CartItem
    {
        public string Sku { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }

    public class CheckoutRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
        public int Age { get; set; }
        public AccountType AccountType { get; set; }
        public string? CompanyTaxNumber { get; set; }
        public string? PromoCode { get; set; }
        public ShippingAddress? Address { get; set; }
        public List<CartItem> Items { get; set; } = new();
    }
}
