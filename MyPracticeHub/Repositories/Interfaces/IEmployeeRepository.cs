using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Employees;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Repositories.Interfaces;

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<PagedResult<Employee>> GetPagedAsync(EmployeeFilterQueryDto filter, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<EmployeeSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}
