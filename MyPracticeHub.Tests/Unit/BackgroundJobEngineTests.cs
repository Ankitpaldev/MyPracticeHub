using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MyPracticeHub.Data;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Jobs;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Implementations;
using MyPracticeHub.Repositories.Interfaces;
using MyPracticeHub.Services.BackgroundJobs.Abstractions;
using MyPracticeHub.Services.BackgroundJobs.Engine;
using MyPracticeHub.Services.Implementations;
using MyPracticeHub.Services.Interfaces;
using MyPracticeHub.Validators;

namespace MyPracticeHub.Tests.Unit;

public sealed class BackgroundJobEngineTests
{
    private sealed class TestTracker
    {
        public int ActiveCount;
        public int MaxObservedConcurrency;
        public int ExecutionCount;
        public ConcurrentBag<int> ExecutedJobIds { get; } = new();
        public TaskCompletionSource<bool> FirstJobStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> AllowFinish { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed class TestPayload
    {
        public string Mode { get; set; } = "Succeed";
        public int DelayMs { get; set; }
    }

    private sealed class TestControlledJobHandler : BackgroundJobHandlerBase<TestPayload>
    {
        private readonly TestTracker _tracker;

        public TestControlledJobHandler(TestTracker tracker)
        {
            _tracker = tracker;
        }

        public override string JobType => "TestControlled";
        public override string DisplayName => "Test Controlled";
        public override string Description => "Test handler for concurrency, cancellation, and retry verification.";
        public override string SamplePayload => """{"mode":"Succeed","delayMs":0}""";

        protected override async Task ExecuteAsync(
            TestPayload payload,
            BackgroundJobContext context,
            CancellationToken cancellationToken)
        {
            var current = Interlocked.Increment(ref _tracker.ActiveCount);
            UpdateMaxConcurrency(current);
            Interlocked.Increment(ref _tracker.ExecutionCount);
            _tracker.ExecutedJobIds.Add(context.JobId);
            _tracker.FirstJobStarted.TrySetResult(true);

            try
            {
                if (payload.Mode == "WaitUntilSignalOrCancel")
                {
                    await _tracker.AllowFinish.Task.WaitAsync(cancellationToken);
                }
                else if (payload.DelayMs > 0)
                {
                    await Task.Delay(payload.DelayMs, cancellationToken);
                }

                if (payload.Mode == "FailAlways")
                {
                    throw new InvalidOperationException("Simulated permanent failure.");
                }

                if (payload.Mode == "FailOnce" && context.RetryCount == 0)
                {
                    throw new InvalidOperationException("Simulated transient first-attempt failure.");
                }
            }
            finally
            {
                Interlocked.Decrement(ref _tracker.ActiveCount);
            }
        }

        private void UpdateMaxConcurrency(int current)
        {
            while (true)
            {
                var snapshot = _tracker.MaxObservedConcurrency;
                if (current <= snapshot) break;
                if (Interlocked.CompareExchange(ref _tracker.MaxObservedConcurrency, current, snapshot) == snapshot)
                    break;
            }
        }
    }

    private static ServiceProvider BuildTestServiceProvider(
        string databaseName,
        Action<BackgroundJobOptions>? configureOptions = null,
        TestTracker? sharedTracker = null)
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));

        services.AddDbContext<ApplicationDbContext>(opts =>
            opts.UseInMemoryDatabase(databaseName));

        services.Configure<BackgroundJobOptions>(opts =>
        {
            opts.MaxConcurrency = 2;
            opts.ChannelCapacity = 100;
            opts.PollingIntervalSeconds = 1;
            opts.LeaseDurationSeconds = 30;
            opts.LeaseRenewalIntervalSeconds = 10;
            opts.BaseRetryDelaySeconds = 1;
            opts.MaxRetryDelaySeconds = 10;
            opts.ShutdownTimeoutSeconds = 5;
            opts.DefaultMaxRetries = 2;
            configureOptions?.Invoke(opts);
        });

        services.AddSingleton(sharedTracker ?? new TestTracker());
        services.AddScoped<IBackgroundJobRepository, BackgroundJobRepository>();
        services.AddScoped<IBackgroundJobService, BackgroundJobService>();
        services.AddSingleton<IBackgroundJobQueue, ChannelBackgroundJobQueue>();
        services.AddSingleton<IBackgroundJobCancellationRegistry, BackgroundJobCancellationRegistry>();
        services.AddSingleton<IBackgroundJobHandlerRegistry, BackgroundJobHandlerRegistry>();
        services.AddScoped<IBackgroundJobHandler, TestControlledJobHandler>();
        services.AddSingleton<BackgroundJobProcessorService>();

        return services.BuildServiceProvider();
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> predicate, int timeoutMs = 6000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            if (await predicate())
                return;

            await Task.Delay(50);
        }

        throw new TimeoutException($"Condition was not satisfied within {timeoutMs}ms.");
    }

    [Fact]
    public async Task SubmitJob_PersistsAndDeduplicatesByIdempotencyKey()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var sp = BuildTestServiceProvider(dbName);
        await using var scope = sp.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();

        var payload = JsonSerializer.SerializeToElement(new { mode = "Succeed" });
        var dto = new SubmitJobDto
        {
            JobType = "TestControlled",
            Payload = payload,
            Priority = 25,
            MaxRetries = 4,
            CorrelationId = "corr-123",
            IdempotencyKey = "idem-unique-1"
        };

        var (first, firstCreated) = await service.SubmitJobAsync(dto, "user-1");
        var (second, secondCreated) = await service.SubmitJobAsync(dto, "user-1");

        Assert.True(firstCreated);
        Assert.False(secondCreated);
        Assert.Equal(first.Id, second.Id);
        Assert.Equal("TestControlled", first.JobType);
        Assert.Equal(JobStatus.Pending, first.Status);
        Assert.Equal(25, first.Priority);
        Assert.Equal(4, first.MaxRetries);
        Assert.Equal("corr-123", first.CorrelationId);
    }

    [Fact]
    public async Task SubmitJob_NormalizesWhitespaceIdempotencyKeyToNull_AndRejectsTooLongKey()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var sp = BuildTestServiceProvider(dbName);
        await using var scope = sp.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();

        var (blankKeyJob, _) = await service.SubmitJobAsync(new SubmitJobDto
        {
            JobType = "TestControlled",
            IdempotencyKey = "   "
        }, "user-1");

        Assert.Null(blankKeyJob.IdempotencyKey);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.SubmitJobAsync(new SubmitJobDto
            {
                JobType = "TestControlled",
                IdempotencyKey = new string('a', 129)
            }, "user-1"));
    }

    [Fact]
    public async Task Validator_RejectsUnknownJobTypeAndInvalidRanges()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var sp = BuildTestServiceProvider(dbName);
        var registry = sp.GetRequiredService<IBackgroundJobHandlerRegistry>();
        var validator = new SubmitJobDtoValidator(registry);

        var result = validator.Validate(new SubmitJobDto
        {
            JobType = "NonExistentJob",
            Priority = 200,
            MaxRetries = -1
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(SubmitJobDto.JobType));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(SubmitJobDto.Priority));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(SubmitJobDto.MaxRetries));
    }

    [Fact]
    public async Task Processor_ExecutesAndCompletesJobSuccessfully()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var sp = BuildTestServiceProvider(dbName);
        var processor = sp.GetRequiredService<BackgroundJobProcessorService>();

        await processor.StartAsync(CancellationToken.None);
        try
        {
            int jobId;
            await using (var scope = sp.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();
                var (job, _) = await service.SubmitJobAsync(new SubmitJobDto
                {
                    JobType = "TestControlled",
                    Payload = JsonSerializer.SerializeToElement(new { mode = "Succeed", delayMs = 20 })
                }, "user-1");
                jobId = job.Id;
            }

            await WaitUntilAsync(async () =>
            {
                await using var scope = sp.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();
                var current = await service.GetByIdAsync(jobId);
                return current.Status == JobStatus.Completed;
            });

            await using var verifyScope = sp.CreateAsyncScope();
            var finalJob = await verifyScope.ServiceProvider.GetRequiredService<IBackgroundJobService>().GetByIdAsync(jobId);
            Assert.Equal(JobStatus.Completed, finalJob.Status);
            Assert.NotNull(finalJob.StartedAt);
            Assert.NotNull(finalJob.CompletedAt);
            Assert.Null(finalJob.LockedBy);
            Assert.Null(finalJob.LastError);
        }
        finally
        {
            await processor.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Processor_RetriesWithBackoffAndTransitionsToFailedWhenExhausted()
    {
        var dbName = Guid.NewGuid().ToString();
        var tracker = new TestTracker();
        await using var sp = BuildTestServiceProvider(dbName, opts =>
        {
            opts.BaseRetryDelaySeconds = 1;
            opts.PollingIntervalSeconds = 1;
        }, tracker);

        var processor = sp.GetRequiredService<BackgroundJobProcessorService>();
        await processor.StartAsync(CancellationToken.None);

        try
        {
            int failOnceId;
            int failAlwaysId;
            await using (var scope = sp.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();

                var (j1, _) = await service.SubmitJobAsync(new SubmitJobDto
                {
                    JobType = "TestControlled",
                    MaxRetries = 2,
                    Payload = JsonSerializer.SerializeToElement(new { mode = "FailOnce" })
                }, "user-1");
                failOnceId = j1.Id;

                var (j2, _) = await service.SubmitJobAsync(new SubmitJobDto
                {
                    JobType = "TestControlled",
                    MaxRetries = 1,
                    Payload = JsonSerializer.SerializeToElement(new { mode = "FailAlways" })
                }, "user-1");
                failAlwaysId = j2.Id;
            }

            await WaitUntilAsync(async () =>
            {
                await using var scope = sp.CreateAsyncScope();
                var svc = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();
                var a = await svc.GetByIdAsync(failOnceId);
                var b = await svc.GetByIdAsync(failAlwaysId);
                return a.Status == JobStatus.Completed && b.Status == JobStatus.Failed;
            }, timeoutMs: 10_000);

            await using var verifyScope = sp.CreateAsyncScope();
            var verifySvc = verifyScope.ServiceProvider.GetRequiredService<IBackgroundJobService>();
            var succeededAfterRetry = await verifySvc.GetByIdAsync(failOnceId);
            var permanentlyFailed = await verifySvc.GetByIdAsync(failAlwaysId);

            Assert.Equal(JobStatus.Completed, succeededAfterRetry.Status);
            Assert.Equal(1, succeededAfterRetry.RetryCount);

            Assert.Equal(JobStatus.Failed, permanentlyFailed.Status);
            Assert.Equal(1, permanentlyFailed.RetryCount);
            Assert.Contains("Simulated permanent failure", permanentlyFailed.LastError);
            Assert.NotNull(permanentlyFailed.CompletedAt);
        }
        finally
        {
            await processor.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task CancelJob_CancelsBothPendingAndRunningJobs()
    {
        var dbName = Guid.NewGuid().ToString();
        var tracker = new TestTracker();
        await using var sp = BuildTestServiceProvider(dbName, opts => opts.MaxConcurrency = 1, tracker);

        // 1. Cancel a Pending job before processor starts
        int pendingJobId;
        await using (var scope = sp.CreateAsyncScope())
        {
            var svc = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();
            var (pendingJob, _) = await svc.SubmitJobAsync(new SubmitJobDto
            {
                JobType = "TestControlled",
                Payload = JsonSerializer.SerializeToElement(new { mode = "Succeed" })
            }, "user-1");
            pendingJobId = pendingJob.Id;

            var cancelledPending = await svc.CancelJobAsync(pendingJobId);
            Assert.Equal(JobStatus.Cancelled, cancelledPending.Status);
            Assert.True(cancelledPending.CancellationRequested);
        }

        // 2. Start processor and cancel an actively executing job
        var processor = sp.GetRequiredService<BackgroundJobProcessorService>();
        await processor.StartAsync(CancellationToken.None);
        try
        {
            int runningJobId;
            await using (var scope = sp.CreateAsyncScope())
            {
                var svc = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();
                var (runningJob, _) = await svc.SubmitJobAsync(new SubmitJobDto
                {
                    JobType = "TestControlled",
                    Payload = JsonSerializer.SerializeToElement(new { mode = "WaitUntilSignalOrCancel" })
                }, "user-1");
                runningJobId = runningJob.Id;
            }

            await tracker.FirstJobStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

            await using (var cancelScope = sp.CreateAsyncScope())
            {
                var svc = cancelScope.ServiceProvider.GetRequiredService<IBackgroundJobService>();
                await svc.CancelJobAsync(runningJobId);
            }

            await WaitUntilAsync(async () =>
            {
                await using var scope = sp.CreateAsyncScope();
                var current = await scope.ServiceProvider.GetRequiredService<IBackgroundJobService>().GetByIdAsync(runningJobId);
                return current.Status == JobStatus.Cancelled;
            });

            await using var verifyScope = sp.CreateAsyncScope();
            var finalRunning = await verifyScope.ServiceProvider.GetRequiredService<IBackgroundJobService>().GetByIdAsync(runningJobId);
            Assert.Equal(JobStatus.Cancelled, finalRunning.Status);
            Assert.DoesNotContain(pendingJobId, tracker.ExecutedJobIds);
        }
        finally
        {
            tracker.AllowFinish.TrySetResult(true);
            await processor.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Processor_EnforcesMaxConcurrencyLimit()
    {
        var dbName = Guid.NewGuid().ToString();
        var tracker = new TestTracker();
        await using var sp = BuildTestServiceProvider(dbName, opts => opts.MaxConcurrency = 2, tracker);
        var processor = sp.GetRequiredService<BackgroundJobProcessorService>();

        await processor.StartAsync(CancellationToken.None);
        try
        {
            var ids = new List<int>();
            await using (var scope = sp.CreateAsyncScope())
            {
                var svc = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();
                for (var i = 0; i < 6; i++)
                {
                    var (job, _) = await svc.SubmitJobAsync(new SubmitJobDto
                    {
                        JobType = "TestControlled",
                        Payload = JsonSerializer.SerializeToElement(new { mode = "Succeed", delayMs = 150 })
                    }, "user-1");
                    ids.Add(job.Id);
                }
            }

            await WaitUntilAsync(async () =>
            {
                await using var scope = sp.CreateAsyncScope();
                var svc = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();
                var summary = await svc.GetSummaryAsync();
                return summary.CompletedCount == 6;
            }, timeoutMs: 8000);

            Assert.InRange(tracker.MaxObservedConcurrency, 1, 2);
            Assert.Equal(6, tracker.ExecutionCount);
        }
        finally
        {
            await processor.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Processor_RecoversPersistedPendingAndExpiredLeaseJobsAfterCrashRestart()
    {
        var dbName = Guid.NewGuid().ToString();
        int crashedJobId;
        int pendingJobId;

        // Simulate prior instance persisting a Pending job and crashing mid-flight on a Processing job with expired lease
        await using (var seedSp = BuildTestServiceProvider(dbName))
        await using (var scope = seedSp.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var crashedJob = new BackgroundJob
            {
                JobType = "TestControlled",
                Payload = """{"mode":"Succeed","delayMs":10}""",
                Status = JobStatus.Processing,
                LockedBy = "dead-instance-1",
                LockedUntil = DateTime.UtcNow.AddSeconds(-30),
                StartedAt = DateTime.UtcNow.AddMinutes(-2),
                CreatedAt = DateTime.UtcNow.AddMinutes(-2),
                CorrelationId = "crash-recovery"
            };
            var pendingJob = new BackgroundJob
            {
                JobType = "TestControlled",
                Payload = """{"mode":"Succeed","delayMs":10}""",
                Status = JobStatus.Pending,
                CreatedAt = DateTime.UtcNow.AddMinutes(-1),
                CorrelationId = "restart-recovery"
            };
            db.BackgroundJobs.AddRange(crashedJob, pendingJob);
            await db.SaveChangesAsync();
            crashedJobId = crashedJob.Id;
            pendingJobId = pendingJob.Id;
        }

        // Fresh instance starts with empty in-memory Channel -> must recover both jobs from database
        await using var restartedSp = BuildTestServiceProvider(dbName);
        var processor = restartedSp.GetRequiredService<BackgroundJobProcessorService>();
        await processor.StartAsync(CancellationToken.None);

        try
        {
            await WaitUntilAsync(async () =>
            {
                await using var scope = restartedSp.CreateAsyncScope();
                var svc = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();
                var a = await svc.GetByIdAsync(crashedJobId);
                var b = await svc.GetByIdAsync(pendingJobId);
                return a.Status == JobStatus.Completed && b.Status == JobStatus.Completed;
            });
        }
        finally
        {
            await processor.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task TryClaimJob_PreventsConcurrentDuplicateExecutionAcrossMultipleWorkers()
    {
        var dbName = Guid.NewGuid().ToString();
        int jobId;

        await using var sp = BuildTestServiceProvider(dbName);
        await using (var seedScope = sp.CreateAsyncScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var job = new BackgroundJob
            {
                JobType = "TestControlled",
                Payload = "{}",
                Status = JobStatus.Pending,
                CorrelationId = "race-test"
            };
            db.BackgroundJobs.Add(job);
            await db.SaveChangesAsync();
            jobId = job.Id;
        }

        var claimTasks = Enumerable.Range(1, 8).Select(async i =>
        {
            await using var scope = sp.CreateAsyncScope();
            var repo = scope.ServiceProvider.GetRequiredService<IBackgroundJobRepository>();
            return await repo.TryClaimJobAsync(jobId, $"worker-{i}", TimeSpan.FromSeconds(30));
        });

        var claims = await Task.WhenAll(claimTasks);
        var winners = claims.Where(c => c is not null).ToList();

        Assert.Single(winners);
        Assert.Equal(JobStatus.Processing, winners[0]!.Status);
    }
}
