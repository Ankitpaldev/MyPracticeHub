using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using MyPracticeHub.Models.DTOs.Auth;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Jobs;
using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Tests.Integration;

[Collection("IntegrationTests")]
public sealed class JobsIntegrationTests
{
    private readonly CustomWebApplicationFactory _factory;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public JobsIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = _factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "developer@practicehub.dev",
            Password = "User@123"
        });
        loginResp.EnsureSuccessStatusCode();

        var authPayload = await loginResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>(JsonOptions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authPayload!.Data!.Token);
        return client;
    }

    [Fact]
    public async Task JobsEndpoints_EnforceAuthAndServeUiAssets()
    {
        var unauthClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var apiResp = await unauthClient.GetAsync("/api/jobs");
        Assert.Equal(HttpStatusCode.Unauthorized, apiResp.StatusCode);

        var mvcResp = await unauthClient.GetAsync("/Jobs");
        Assert.Equal(HttpStatusCode.Redirect, mvcResp.StatusCode);
        Assert.Contains("/Account/Login", mvcResp.Headers.Location?.ToString());

        Assert.Equal(HttpStatusCode.OK, (await unauthClient.GetAsync("/js/jobs.js")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await unauthClient.GetAsync("/css/jobs.css")).StatusCode);
    }

    [Fact]
    public async Task JobsApi_EndToEndLifecycle_SubmitFilterDetailsCancelRetryAndIdempotency()
    {
        var client = await CreateAuthenticatedClientAsync();

        // 1. Registered job types & summary
        var typesResp = await client.GetAsync("/api/jobs/types");
        Assert.Equal(HttpStatusCode.OK, typesResp.StatusCode);
        var typesPayload = await typesResp.Content.ReadFromJsonAsync<ApiResponse<List<JobTypeInfoDto>>>(JsonOptions);
        Assert.NotNull(typesPayload?.Data);
        Assert.Contains(typesPayload.Data, t => t.JobType == "EmailNotification");

        var summaryResp = await client.GetAsync("/api/jobs/summary");
        Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);

        // 2. Validation error on unknown job type
        var invalidResp = await client.PostAsJsonAsync("/api/jobs", new SubmitJobDto
        {
            JobType = "UnknownJobType",
            Priority = 5
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidResp.StatusCode);

        // 3. Submit job with idempotency key and verify deduplication
        var idemKey = $"it-idem-{Guid.NewGuid():N}";
        var submitDto = new SubmitJobDto
        {
            JobType = "EmailNotification",
            Priority = 20,
            MaxRetries = 2,
            IdempotencyKey = idemKey,
            CorrelationId = "it-corr-01",
            Payload = JsonSerializer.SerializeToElement(new
            {
                to = "integration@practicehub.dev",
                subject = "Integration Test",
                simulateDelayMs = 20,
                failAttempts = 0
            })
        };

        var createResp = await client.PostAsJsonAsync("/api/jobs", submitDto);
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = (await createResp.Content.ReadFromJsonAsync<ApiResponse<BackgroundJobDto>>(JsonOptions))!.Data!;

        var replayResp = await client.PostAsJsonAsync("/api/jobs", submitDto);
        Assert.Equal(HttpStatusCode.OK, replayResp.StatusCode);
        var replayed = (await replayResp.Content.ReadFromJsonAsync<ApiResponse<BackgroundJobDto>>(JsonOptions))!.Data!;
        Assert.Equal(created.Id, replayed.Id);

        // 4. Wait until background worker completes the job
        BackgroundJobDto? completed = null;
        for (var i = 0; i < 40; i++)
        {
            var getResp = await client.GetAsync($"/api/jobs/{created.Id}");
            Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);
            completed = (await getResp.Content.ReadFromJsonAsync<ApiResponse<BackgroundJobDto>>(JsonOptions))!.Data!;
            if (completed.Status == JobStatus.Completed)
                break;

            await Task.Delay(150);
        }
        Assert.NotNull(completed);
        Assert.Equal(JobStatus.Completed, completed.Status);

        // 5. Submit failing job (MaxRetries = 0) -> observe Failed -> manual Retry -> observe 409 on Completed retry
        var failSubmitResp = await client.PostAsJsonAsync("/api/jobs", new SubmitJobDto
        {
            JobType = "WebhookDispatch",
            MaxRetries = 0,
            Payload = JsonSerializer.SerializeToElement(new
            {
                endpoint = "https://hooks.practicehub.dev/fail",
                steps = 1,
                stepDelayMs = 10,
                failAlways = true
            })
        });
        Assert.Equal(HttpStatusCode.Created, failSubmitResp.StatusCode);
        var failingJob = (await failSubmitResp.Content.ReadFromJsonAsync<ApiResponse<BackgroundJobDto>>(JsonOptions))!.Data!;

        for (var i = 0; i < 40; i++)
        {
            var poll = await client.GetFromJsonAsync<ApiResponse<BackgroundJobDto>>($"/api/jobs/{failingJob.Id}", JsonOptions);
            failingJob = poll!.Data!;
            if (failingJob.Status == JobStatus.Failed)
                break;
            await Task.Delay(150);
        }
        Assert.Equal(JobStatus.Failed, failingJob.Status);

        var retryResp = await client.PostAsync($"/api/jobs/{failingJob.Id}/retry", null);
        Assert.Equal(HttpStatusCode.OK, retryResp.StatusCode);

        // Retrying a Completed job must return 409 Conflict
        var conflictRetry = await client.PostAsync($"/api/jobs/{completed.Id}/retry", null);
        Assert.Equal(HttpStatusCode.Conflict, conflictRetry.StatusCode);

        // 6. Submit long-running job -> Cancel -> verify Cancelled
        var longJobResp = await client.PostAsJsonAsync("/api/jobs", new SubmitJobDto
        {
            JobType = "WebhookDispatch",
            Payload = JsonSerializer.SerializeToElement(new
            {
                endpoint = "https://hooks.practicehub.dev/slow",
                steps = 20,
                stepDelayMs = 250
            })
        });
        Assert.Equal(HttpStatusCode.Created, longJobResp.StatusCode);
        var longJob = (await longJobResp.Content.ReadFromJsonAsync<ApiResponse<BackgroundJobDto>>(JsonOptions))!.Data!;

        var cancelResp = await client.PostAsync($"/api/jobs/{longJob.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);

        BackgroundJobDto? cancelledJob = null;
        for (var i = 0; i < 40; i++)
        {
            var poll = await client.GetFromJsonAsync<ApiResponse<BackgroundJobDto>>($"/api/jobs/{longJob.Id}", JsonOptions);
            cancelledJob = poll!.Data!;
            if (cancelledJob.Status == JobStatus.Cancelled)
                break;
            await Task.Delay(150);
        }
        Assert.NotNull(cancelledJob);
        Assert.Equal(JobStatus.Cancelled, cancelledJob.Status);

        // 7. Pagination & Filtering list endpoint
        var listResp = await client.GetAsync($"/api/jobs?search={Uri.EscapeDataString("it-corr-01")}&pageNumber=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listPayload = await listResp.Content.ReadFromJsonAsync<ApiResponse<PagedResult<BackgroundJobDto>>>(JsonOptions);
        Assert.Contains(listPayload!.Data!.Items, j => j.Id == created.Id);

        // 8. 404 on unknown job ID
        var missingResp = await client.GetAsync("/api/jobs/999999999");
        Assert.Equal(HttpStatusCode.NotFound, missingResp.StatusCode);
    }
}
