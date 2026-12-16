using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.API.Ecommerce;

[Route("api/payments")]
public sealed class PaymentsController : EcommerceApiBaseController
{
    private readonly IPaymentService _paymentService;
    private readonly IAntiforgery _antiforgery;

    public PaymentsController(IPaymentService paymentService, IAntiforgery antiforgery)
    {
        _paymentService = paymentService;
        _antiforgery = antiforgery;
    }

    /// <summary>
    /// Initiates or retries a simulated online payment for an unpaid order.
    /// </summary>
    [HttpPost("initiate")]
    [ProducesResponseType(typeof(ApiResponse<PaymentTransactionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Initiate([FromBody] InitiatePaymentDto dto, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync(_antiforgery))
            return AntiforgeryBadRequest();

        var txn = await _paymentService.InitiatePaymentAsync(dto, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        var message = txn.PaymentStatus == Models.Enums.PaymentStatus.Successful
            ? "Simulated payment completed successfully."
            : "Simulated payment declined.";
        return OkResponse(txn, message);
    }

    /// <summary>
    /// Retrieves a single payment transaction by ID.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<PaymentTransactionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var txn = await _paymentService.GetByIdAsync(id, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(txn, "Payment transaction retrieved.");
    }

    /// <summary>
    /// Retrieves payment transaction history for a specific order.
    /// </summary>
    [HttpGet("order/{orderId:int}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PaymentTransactionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByOrder(int orderId, CancellationToken cancellationToken)
    {
        var txns = await _paymentService.GetByOrderIdAsync(orderId, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(txns, "Order payment history retrieved.");
    }
}
