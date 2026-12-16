using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Employees;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.API.EmployeeManagementSystem;


[Route("api/[controller]")]
[ApiController]
[Authorize(AuthenticationSchemes = "Identity.Application," + JwtBearerDefaults.AuthenticationScheme)]
[Produces("application/json")]
public sealed class EmployeeManagementSystemController : ControllerBase
{
    private readonly IEmployeeService _employeeService;
    private readonly IAntiforgery _antiforgery;

    public EmployeeManagementSystemController(
        IEmployeeService employeeService,
        IAntiforgery antiforgery)
    {
        _employeeService = employeeService;
        _antiforgery = antiforgery;
    }

   
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<EmployeeDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] EmployeeFilterQueryDto filter, CancellationToken cancellationToken)
    {
        var result = await _employeeService.GetPagedAsync(filter, cancellationToken);
        return Ok(ApiResponse<PagedResult<EmployeeDto>>.Ok(result, "Employees retrieved."));
    }


    [HttpGet("summary")]
    [ProducesResponseType(typeof(ApiResponse<EmployeeSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var summary = await _employeeService.GetSummaryAsync(cancellationToken);
        return Ok(ApiResponse<EmployeeSummaryDto>.Ok(summary, "Employee summary retrieved."));
    }

  
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<EmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var employee = await _employeeService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<EmployeeDto>.Ok(employee, "Employee details retrieved."));
    }

   
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<EmployeeDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateEmployeeDto dto, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync())
            return BadRequest(ApiResponse<object>.Fail("Invalid or missing anti-forgery token."));

        var created = await _employeeService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(
            nameof(GetById),
            new { id = created.Id },
            ApiResponse<EmployeeDto>.Ok(created, "Employee created successfully."));
    }

  
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<EmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateEmployeeDto dto, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync())
            return BadRequest(ApiResponse<object>.Fail("Invalid or missing anti-forgery token."));

        var updated = await _employeeService.UpdateAsync(id, dto, cancellationToken);
        return Ok(ApiResponse<EmployeeDto>.Ok(updated, "Employee updated successfully."));
    }

    
    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync())
            return BadRequest(ApiResponse<object>.Fail("Invalid or missing anti-forgery token."));

        await _employeeService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { deletedId = id }, "Employee deleted successfully."));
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
