using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;

namespace MyPracticeHub.Services.Interfaces;

public interface IOrderService
{
    Task<PagedResult<OrderListItemDto>> GetPagedAsync(
        string userId,
        bool isAdmin,
        OrderFilterQueryDto filter,
        CancellationToken cancellationToken = default);

    Task<OrderDetailDto> GetByIdAsync(int orderId, string userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> UpdateStatusAsync(int orderId, UpdateOrderStatusDto dto, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> CancelOrderAsync(int orderId, string userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<AdminEcommerceDashboardDto> GetAdminDashboardAsync(CancellationToken cancellationToken = default);
}
