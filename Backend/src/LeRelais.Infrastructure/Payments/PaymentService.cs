using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Entities;
using LeRelais.Domain.Enums;
using LeRelais.Infrastructure.Inventory;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LeRelais.Infrastructure.Payments;

public class PaymentService : IPaymentService
{
    private readonly AppDbContext _db;
    private readonly ITenantProvider _tenant;
    private readonly IPaymentGateway _gateway;
    private readonly IInventoryService _inventory;
    private readonly ILogger<PaymentService> _log;

    public PaymentService(
        AppDbContext db,
        ITenantProvider tenant,
        IPaymentGateway gateway,
        IInventoryService inventory,
        ILogger<PaymentService> log)
    {
        _db = db;
        _tenant = tenant;
        _gateway = gateway;
        _inventory = inventory;
        _log = log;
    }

    public async Task<InitiatePaymentResult> InitiateAsync(InitiatePaymentCommand cmd, CancellationToken ct = default)
    {
        var buyerTenantId = _tenant.TenantId!.Value;

        var invoice = await _db.Invoices
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.Id == cmd.InvoiceId, ct);

        if (invoice is null) return InitiatePaymentResult.Fail("Invoice not found.");
        if (invoice.BuyerTenantId != buyerTenantId) return InitiatePaymentResult.Fail("You are not the buyer on this invoice.");
        if (invoice.Status == InvoiceStatus.Paid) return InitiatePaymentResult.Fail("Invoice is already paid.");
        if (invoice.Status == InvoiceStatus.Voided) return InitiatePaymentResult.Fail("Invoice is voided.");
        if (invoice.Status != InvoiceStatus.Issued) return InitiatePaymentResult.Fail($"Invoice status is {invoice.Status}.");

        var reference = $"PAY-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";

        var gw = await _gateway.InitiateAsync(new GatewayPaymentRequest(
            Reference: reference,
            Amount: invoice.Total,
            Currency: invoice.Currency,
            Method: cmd.Method,
            Description: $"Payment for invoice {invoice.InvoiceNumber}",
            ReturnUrl: $"https://localhost:5177/invoices/{invoice.Id}",
            ResultUrl: $"https://localhost:7087/api/v1/payments/callback"),
            ct);

        if (!gw.Success)
            return InitiatePaymentResult.Fail(gw.Error ?? "Gateway initiation failed.");

        var payment = new Payment
        {
            TenantId = invoice.TenantId,
            BuyerTenantId = invoice.BuyerTenantId,
            InvoiceId = invoice.Id,
            Reference = reference,
            GatewayReference = gw.GatewayReference,
            Status = PaymentStatus.Pending,
            Method = cmd.Method,
            Amount = invoice.Total,
            Currency = invoice.Currency,
            GatewayRedirectUrl = gw.RedirectUrl,
            GatewayInstructions = gw.Instructions,
        };
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);

        return InitiatePaymentResult.Ok(payment.Id, reference, gw.RedirectUrl, gw.Instructions);
    }

    public async Task<CompletePaymentResult> CompleteAsync(Guid paymentId, CancellationToken ct = default)
    {
        // Payment is on the seller's books; the current user is the buyer.
        // Use IgnoreQueryFilters + explicit buyer check.
        var currentTenant = _tenant.TenantId!.Value;
        var payment = await _db.Payments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == paymentId, ct);

        if (payment is null) return CompletePaymentResult.Fail("Payment not found.");
        if (payment.BuyerTenantId != currentTenant) return CompletePaymentResult.Fail("Not authorised for this payment.");
        if (payment.Status != PaymentStatus.Pending)
            return CompletePaymentResult.Fail($"Payment is already {payment.Status}.");

        // Verify with gateway — in production this checks the callback hash,
        // response code, amount match, and that the reference exists.
        var verify = await _gateway.VerifyAsync(payment.Reference, ct);
        if (!verify.Verified)
        {
            payment.Status = verify.Status == PaymentStatus.Failed
                ? PaymentStatus.Failed
                : PaymentStatus.Pending;
            payment.FailureReason = verify.FailureReason ?? "Payment not verified by gateway.";
            if (payment.Status == PaymentStatus.Failed)
                payment.CompletedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
            return CompletePaymentResult.Fail(verify.FailureReason ?? "Payment not verified.");
        }

        var invoice = await _db.Invoices
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.Id == payment.InvoiceId, ct);
        if (invoice is null) return CompletePaymentResult.Fail("Invoice not found.");
        if (invoice.Status == InvoiceStatus.Paid)
            return CompletePaymentResult.Fail("Invoice is already paid.");

        var order = await _db.Orders
            .IgnoreQueryFilters()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == invoice.OrderId, ct);
        if (order is null) return CompletePaymentResult.Fail("Order not found.");

        // Pre-check: all reservations must still be Active before we charge.
        foreach (var line in order.Lines.Where(l => l.ReservationId.HasValue))
        {
            var res = await _db.StockReservations
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == line.ReservationId!.Value && r.Status == ReservationStatus.Active, ct);
            if (res is null)
            {
                payment.Status = PaymentStatus.Failed;
                payment.FailureReason = $"Stock reservation for {line.ProductSku} is no longer valid.";
                payment.CompletedAt = DateTimeOffset.UtcNow;
                await _db.SaveChangesAsync(ct);
                return CompletePaymentResult.Fail(payment.FailureReason);
            }
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        payment.Status = PaymentStatus.Succeeded;
        payment.CompletedAt = DateTimeOffset.UtcNow;

        invoice.Status = InvoiceStatus.Paid;
        invoice.PaidAt = DateTimeOffset.UtcNow;

        foreach (var line in order.Lines.Where(l => l.ReservationId.HasValue))
        {
            var ok = await _inventory.CommitCoreAsync(line.ReservationId!.Value, ct);
            if (!ok)
            {
                _log.LogWarning(
                    "CommitCoreAsync returned false for reservation {ReservationId} during payment {PaymentId}",
                    line.ReservationId, payment.Id);
            }
        }

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return CompletePaymentResult.Ok();
    }
}
