using MyPracticeHub.Models.DTOs.Ecommerce;

namespace MyPracticeHub.Services.Interfaces;

public interface IPaymentService
{
    Task<PaymentTransactionDto> InitiatePaymentAsync(
        InitiatePaymentDto dto,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<PaymentTransactionDto> GetByIdAsync(
        int transactionId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentTransactionDto>> GetByOrderIdAsync(
        int orderId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
