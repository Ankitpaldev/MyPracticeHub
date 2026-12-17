using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Jobs;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.API;


[Route("api/jobs")]
[ApiController]
[Authorize(AuthenticationSchemes = "Identity.Application," + JwtBearerDefaults.AuthenticationScheme)]
[Produces("application/json")]
public sealed class JobsApiController : ControllerBase
{
    private readonly IBackgroundJobService _jobService;
    private readonly IAntiforgery _antiforgery;

    public JobsApiController(
        IBackgroundJobService jobService,
        IAntiforgery antiforgery)
    {
        _jobService = jobService;
        _antiforgery = antiforgery;
    }

  
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<BackgroundJobDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<BackgroundJobDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Submit([FromBody] SubmitJobDto dto, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync())
            return BadRequest(ApiResponse<object>.Fail("Invalid or missing anti-forgery token."));

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var (job, created) = await _jobService.SubmitJobAsync(dto, userId, cancellationToken);

        if (!created)
        {
            return Ok(ApiResponse<BackgroundJobDto>.Ok(
                job,
                "Duplicate submission detected via IdempotencyKey; returning existing job."));
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = job.Id },
            ApiResponse<BackgroundJobDto>.Ok(job, "Background job submitted."));
    }


    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BackgroundJobDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] JobFilterQueryDto filter, CancellationToken cancellationToken)
    {
        var result = await _jobService.GetPagedAsync(filter, cancellationToken);
        return Ok(ApiResponse<PagedResult<BackgroundJobDto>>.Ok(result, "Background jobs retrieved."));
    }

  
    [HttpGet("summary")]
    [ProducesResponseType(typeof(ApiResponse<JobSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var summary = await _jobService.GetSummaryAsync(cancellationToken);
        return Ok(ApiResponse<JobSummaryDto>.Ok(summary, "Job summary retrieved."));
    }


    [HttpGet("types")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<JobTypeInfoDto>>), StatusCodes.Status200OK)]
    public IActionResult GetJobTypes()
    {
        var types = _jobService.GetRegisteredJobTypes();
        return Ok(ApiResponse<IReadOnlyList<JobTypeInfoDto>>.Ok(types, "Registered job types retrieved."));
    }

  
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<BackgroundJobDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var job = await _jobService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<BackgroundJobDto>.Ok(job, "Background job retrieved."));
    }


    [HttpPost("{id:int}/retry")]
    [ProducesResponseType(typeof(ApiResponse<BackgroundJobDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Retry(int id, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync())
            return BadRequest(ApiResponse<object>.Fail("Invalid or missing anti-forgery token."));

        var job = await _jobService.RetryJobAsync(id, cancellationToken);
        return Ok(ApiResponse<BackgroundJobDto>.Ok(job, "Failed job queued for retry."));
    }

  
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<BackgroundJobDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync())
            return BadRequest(ApiResponse<object>.Fail("Invalid or missing anti-forgery token."));

        var job = await _jobService.CancelJobAsync(id, cancellationToken);
        return Ok(ApiResponse<BackgroundJobDto>.Ok(job, "Job cancellation requested."));
    }

    private async Task<bool> ValidateCookieAntiforgeryAsync()
    {
        var authHeader = Request.Headers.Authorization.ToString();
        if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return true;

        try
        {
            await _antiforgery.ValidateRequestAsync(HttpContext);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }
}
