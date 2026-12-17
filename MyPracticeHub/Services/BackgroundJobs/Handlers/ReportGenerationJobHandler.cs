using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Services.BackgroundJobs.Abstractions;

namespace MyPracticeHub.Services.BackgroundJobs.Handlers;

public sealed class ReportGenerationPayload
{
    public string ReportType { get; set; } = "PlatformOverview";
    public int SimulateDelayMs { get; set; } = 500;
}

/// <summary>
/// Aggregates domain metrics from SQL Server using the job's scoped ApplicationDbContext.
/// Read-only aggregation is naturally idempotent across retries.
/// </summary>
public sealed class ReportGenerationJobHandler : BackgroundJobHandlerBase<ReportGenerationPayload>
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ILogger<ReportGenerationJobHandler> _logger;

    public ReportGenerationJobHandler(
        ApplicationDbContext dbContext,
        ILogger<ReportGenerationJobHandler> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public override string JobType => "ReportGeneration";
    public override string DisplayName => "Report Generation";
    public override string Description => "Aggregates live database statistics for Practice Projects, Employees, and Orders in an isolated DI scope.";
    public override string SamplePayload => """{"reportType":"PlatformOverview","simulateDelayMs":600}""";

    protected override async Task ExecuteAsync(
        ReportGenerationPayload payload,
        BackgroundJobContext context,
        CancellationToken cancellationToken)
    {
        var projectCount = await _dbContext.PracticeProjects.CountAsync(cancellationToken);
        var employeeCount = await _dbContext.Employees.CountAsync(cancellationToken);
        var orderCount = await _dbContext.Orders.CountAsync(cancellationToken);

        if (payload.SimulateDelayMs > 0)
        {
            await Task.Delay(Math.Clamp(payload.SimulateDelayMs, 0, 30_000), cancellationToken);
        }

        _logger.LogInformation(
            "Generated {ReportType} report: {ProjectCount} projects, {EmployeeCount} employees, {OrderCount} orders (JobId: {JobId}, CorrelationId: {CorrelationId})",
            payload.ReportType, projectCount, employeeCount, orderCount, context.JobId, context.CorrelationId);
    }
}
