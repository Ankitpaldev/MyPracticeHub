using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using MyPracticeHub.Models.DTOs.Auth;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Employees;
using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Tests.Integration;

[Collection("IntegrationTests")]
public sealed class ApiIntegrationTests
{
    private readonly CustomWebApplicationFactory _factory;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public ApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task UnauthenticatedRequests_EnforceDualAuthSchemes()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // API must return 401 JSON (never redirect to HTML login)
        var apiResponse = await client.GetAsync("/api/projects");
        Assert.Equal(HttpStatusCode.Unauthorized, apiResponse.StatusCode);

        // MVC UI must redirect to /Account/Login
        var mvcResponse = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, mvcResponse.StatusCode);
        Assert.Contains("/Account/Login", mvcResponse.Headers.Location?.ToString());

        // Swagger & static assets must load cleanly
        var swaggerResp = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, swaggerResp.StatusCode);

        var cssResp = await client.GetAsync("/css/site.css");
        Assert.Equal(HttpStatusCode.OK, cssResp.StatusCode);

        var jsResp = await client.GetAsync("/js/site.js");
        Assert.Equal(HttpStatusCode.OK, jsResp.StatusCode);
    }

    [Fact]
    public async Task AuthAndProjectsEndpoints_EndToEndCrudAndValidationWork()
    {
        var client = _factory.CreateClient();

        // 1. Login as seeded developer
        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "developer@practicehub.dev",
            Password = "User@123"
        });
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);

        var authPayload = await loginResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>(JsonOptions);
        Assert.NotNull(authPayload?.Data?.Token);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authPayload.Data.Token);

        // 2. Verify /api/auth/me
        var meResp = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);

        // 3. Verify 400 validation envelope on invalid input
        var invalidCreate = await client.PostAsJsonAsync("/api/projects", new CreateProjectDto
        {
            Name = "x",
            Description = "short",
            CategoryId = 0
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidCreate.StatusCode);
        var errorPayload = await invalidCreate.Content.ReadFromJsonAsync<ApiResponse<object>>(JsonOptions);
        Assert.False(errorPayload!.Success);
        Assert.NotEmpty(errorPayload.Errors);

        // 4. Verify 404 on missing project
        var notFoundResp = await client.GetAsync("/api/projects/999999");
        Assert.Equal(HttpStatusCode.NotFound, notFoundResp.StatusCode);

        // 5. Create -> Get -> Patch Status -> Add/Remove Tech -> Add/Remove Note -> Delete
        var createResp = await client.PostAsJsonAsync("/api/projects", new CreateProjectDto
        {
            Name = "Integration Test Project",
            Description = "Full integration test verifying REST API lifecycle.",
            CategoryId = 3,
            DifficultyLevel = DifficultyLevel.Intermediate,
            Status = ProjectStatus.InProgress,
            ProgressPercentage = 40
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = (await createResp.Content.ReadFromJsonAsync<ApiResponse<ProjectDetailDto>>(JsonOptions))!.Data!;

        var patchResp = await client.PatchAsJsonAsync($"/api/projects/{created.Id}/status", new UpdateProjectStatusDto
        {
            Status = ProjectStatus.Completed
        });
        Assert.Equal(HttpStatusCode.OK, patchResp.StatusCode);
        var patched = (await patchResp.Content.ReadFromJsonAsync<ApiResponse<ProjectDetailDto>>(JsonOptions))!.Data!;
        Assert.Equal(100, patched.ProgressPercentage);

        var addTechResp = await client.PostAsJsonAsync($"/api/projects/{created.Id}/technologies", new AddTechnologyDto
        {
            Name = "xUnit",
            Version = "2.9",
            CategoryTag = "Testing"
        });
        Assert.Equal(HttpStatusCode.Created, addTechResp.StatusCode);
        var tech = (await addTechResp.Content.ReadFromJsonAsync<ApiResponse<ProjectTechnologyDto>>(JsonOptions))!.Data!;

        var delTechResp = await client.DeleteAsync($"/api/projects/{created.Id}/technologies/{tech.Id}");
        Assert.Equal(HttpStatusCode.OK, delTechResp.StatusCode);

        var addNoteResp = await client.PostAsJsonAsync($"/api/projects/{created.Id}/notes", new CreateProjectNoteDto
        {
            Title = "Integration Takeaway",
            Content = "Verified tech and note endpoints end-to-end.",
            NoteType = NoteType.KeyTakeaway
        });
        Assert.Equal(HttpStatusCode.Created, addNoteResp.StatusCode);
        var note = (await addNoteResp.Content.ReadFromJsonAsync<ApiResponse<ProjectNoteDto>>(JsonOptions))!.Data!;

        var delNoteResp = await client.DeleteAsync($"/api/projects/{created.Id}/notes/{note.Id}");
        Assert.Equal(HttpStatusCode.OK, delNoteResp.StatusCode);

        var deleteResp = await client.DeleteAsync($"/api/projects/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteResp.StatusCode);
    }

    [Fact]
    public async Task RegisterNewUser_IssuesTokenAndProtectsAdminEndpoint()
    {
        var client = _factory.CreateClient();
        var uniqueEmail = $"qa-{Guid.NewGuid():N}@practicehub.dev";

        var regResp = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FullName = "QA Tester",
            Email = uniqueEmail,
            Password = "Password123",
            ConfirmPassword = "Password123",
            JobTitle = "QA Engineer"
        });
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);

        var payload = await regResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>(JsonOptions);
        Assert.NotNull(payload?.Data?.Token);
        Assert.Contains("User", payload.Data.User.Roles);

        // User role must NOT be able to access Admin MVC Console
        var noRedirectClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var adminResp = await noRedirectClient.GetAsync("/Admin/Admin/Index");
        Assert.Equal(HttpStatusCode.Redirect, adminResp.StatusCode);
    }

    [Fact]
    public async Task EmployeeManagementSystem_EndToEndCrudAndSecurityWork()
    {
        var unauthClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        // API must return 401 when unauthenticated
        var unauthApi = await unauthClient.GetAsync("/api/EmployeeManagementSystem");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthApi.StatusCode);

        // MVC /Employee must redirect to /Account/Login when unauthenticated
        var unauthMvc = await unauthClient.GetAsync("/Employee");
        Assert.Equal(HttpStatusCode.Redirect, unauthMvc.StatusCode);
        Assert.Contains("/Account/Login", unauthMvc.Headers.Location?.ToString());

        // Static assets must return 200
        Assert.Equal(HttpStatusCode.OK, (await unauthClient.GetAsync("/js/employee.js")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await unauthClient.GetAsync("/css/employee.css")).StatusCode);

        // Authenticate via JWT
        var client = _factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "developer@practicehub.dev",
            Password = "User@123"
        });
        var token = (await loginResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>(JsonOptions))!.Data!.Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Summary endpoint
        var summaryResp = await client.GetAsync("/api/EmployeeManagementSystem/summary");
        Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);

        // 400 validation check
        var invalidResp = await client.PostAsJsonAsync("/api/EmployeeManagementSystem", new CreateEmployeeDto
        {
            FullName = "",
            Email = "bad-email",
            PhoneNumber = "x",
            Salary = -10
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidResp.StatusCode);

        // Create -> Get -> Update -> Delete
        var uniqueEmail = $"emp-{Guid.NewGuid():N}@practicehub.dev";
        var createResp = await client.PostAsJsonAsync("/api/EmployeeManagementSystem", new CreateEmployeeDto
        {
            FullName = "Integration Employee",
            Email = uniqueEmail,
            PhoneNumber = "+1 555-010-2020",
            Department = "Engineering",
            Designation = "API Engineer",
            Salary = 105000m,
            JoiningDate = DateTime.UtcNow.Date,
            Status = EmployeeStatus.Active
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = (await createResp.Content.ReadFromJsonAsync<ApiResponse<EmployeeDto>>(JsonOptions))!.Data!;

        var getResp = await client.GetAsync($"/api/EmployeeManagementSystem/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        var updateResp = await client.PutAsJsonAsync($"/api/EmployeeManagementSystem/{created.Id}", new UpdateEmployeeDto
        {
            FullName = "Integration Employee Updated",
            Email = uniqueEmail,
            PhoneNumber = "+1 555-010-2020",
            Department = "DevOps",
            Designation = "Principal Engineer",
            Salary = 125000m,
            JoiningDate = created.JoiningDate,
            Status = EmployeeStatus.OnLeave
        });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = (await updateResp.Content.ReadFromJsonAsync<ApiResponse<EmployeeDto>>(JsonOptions))!.Data!;
        Assert.Equal("DevOps", updated.Department);
        Assert.Equal(EmployeeStatus.OnLeave, updated.Status);

        var deleteResp = await client.DeleteAsync($"/api/EmployeeManagementSystem/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteResp.StatusCode);

        var notFoundResp = await client.GetAsync($"/api/EmployeeManagementSystem/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, notFoundResp.StatusCode);
    }
}
