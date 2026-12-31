using LeRelais.Api.Contracts;
using LeRelais.Domain.Enums;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Payments;
using LeRelais.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/payments")]
public class PaymentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPaymentService _payments;
    private readonly PaynowGatewayStub _stub;
    private readonly ITenantProvider _tenant;

    public PaymentsController(
        AppDbContext db,
        IPaymentService payments,
        PaynowGatewayStub stub,
        ITenantProvider tenant)
    {
        _db = db;
        _payments = payments;
        _stub = stub;
        _tenant = tenant;
    }

    [HttpPost("initiate")]
    public async Task<ActionResult<InitiatePaymentResponse>> Initiate(InitiatePaymentRequest req)
    {
        if (!Enum.TryParse<PaymentMethod>(req.Method, ignoreCase: true, out var method))
            return BadRequest(new InitiatePaymentResponse(false, null, null, null, null, $"Unknown method {req.Method}."));

        var result = await _payments.InitiateAsync(new InitiatePaymentCommand(req.InvoiceId, method));
        return Ok(new InitiatePaymentResponse(
            result.Success, result.PaymentId, result.Reference,
            result.RedirectUrl, result.Instructions, result.Error));
    }

    [HttpPost("{id}/simulate")]
    public async Task<ActionResult> Simulate(Guid id, SimulatePaymentRequest req)
    {
        var payment = await _db.Payments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == id);
        if (payment is null) return NotFound();

        // Demo-only: this stands in for Paynow sending us a callback.
        // A real Paynow integration would POST to a /callback endpoint with
        // a signed payload, and the merchant would verify the hash before
        // completing. The stub just flips state.
        var success = string.Equals(req.Outcome, "success", StringComparison.OrdinalIgnoreCase);
        _stub.SimulateOutcome(payment.Reference, success,
            success ? null : "Simulated decline by user");

        var result = await _payments.CompleteAsync(id);
        return result.Success
            ? Ok(new { paymentId = id, status = "Succeeded" })
            : BadRequest(new { error = result.Error });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PaymentSummaryDto>> Get(Guid id)
    {
        var payment = await _db.Payments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == id);
        if (payment is null) return NotFound();

        var currentTenant = _tenant.TenantId!.Value;
        if (payment.TenantId != currentTenant && payment.BuyerTenantId != currentTenant)
            return Forbid();

        return Ok(new PaymentSummaryDto(
            payment.Id, payment.Reference, payment.Status.ToString(),
            payment.Method.ToString(), payment.Amount, payment.Currency,
            payment.CreatedAt, payment.CompletedAt, payment.FailureReason));
    }

    [HttpGet("for-invoice/{invoiceId}")]
    public async Task<ActionResult<List<PaymentSummaryDto>>> ForInvoice(Guid invoiceId)
    {
        var invoice = await _db.Invoices
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (invoice is null) return NotFound();

        var currentTenant = _tenant.TenantId!.Value;
        if (invoice.TenantId != currentTenant && invoice.BuyerTenantId != currentTenant)
            return Forbid();

        var payments = await _db.Payments
            .IgnoreQueryFilters()
            .Where(p => p.InvoiceId == invoiceId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return Ok(payments.Select(p => new PaymentSummaryDto(
            p.Id, p.Reference, p.Status.ToString(), p.Method.ToString(),
            p.Amount, p.Currency, p.CreatedAt, p.CompletedAt, p.FailureReason)));
    }
}
