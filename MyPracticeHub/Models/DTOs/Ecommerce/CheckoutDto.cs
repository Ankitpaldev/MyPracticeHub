using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Models.DTOs.Ecommerce;

public sealed class CheckoutRequestDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = "United States";
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;
    public bool SimulatePaymentFailure { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? Notes { get; set; }
}
