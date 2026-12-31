using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Enums;

namespace LeRelais.Domain.Entities;

public class Payment : ITenantEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Seller's tenant (owner of the invoice being paid)
    public Guid TenantId { get; set; }
    public Guid BuyerTenantId { get; set; }

    public Guid InvoiceId { get; set; }

    public string Reference { get; set; } = default!;         // our reference for the gateway
    public string? GatewayReference { get; set; }             // gateway's reference

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public PaymentMethod Method { get; set; }

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";

    public string? GatewayRedirectUrl { get; set; }
    public string? GatewayInstructions { get; set; }
    public string? FailureReason { get; set; }
    public string? GatewayResponse { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }
}
