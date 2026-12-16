using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Repositories.Interfaces;

public interface IOrderRepository : IRepository<Order>
{
    Task<PagedResult<Order>> GetPagedAsync(
        string? customerId,
        bool includeAllUsers,
        OrderFilterQueryDto filter,
        CancellationToken cancellationToken = default);

    Task<Order?> GetDetailedByIdAsync(int orderId, CancellationToken cancellationToken = default);
    Task<Order?> GetByIdempotencyKeyAsync(string customerId, string idempotencyKey, CancellationToken cancellationToken = default);
    Task<PaymentTransaction?> GetTransactionByIdAsync(int transactionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentTransaction>> GetTransactionsByOrderIdAsync(int orderId, CancellationToken cancellationToken = default);
    Task<AdminEcommerceDashboardDto> GetAdminDashboardAsync(CancellationToken cancellationToken = default);
}
