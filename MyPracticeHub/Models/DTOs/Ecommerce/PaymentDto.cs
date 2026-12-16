using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Models.DTOs.Ecommerce;

public sealed class PaymentTransactionDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string TransactionReference { get; set; } = string.Empty;
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public decimal Amount { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}

public sealed class InitiatePaymentDto
{
    public int OrderId { get; set; }
    public bool SimulateSuccess { get; set; } = true;
}
