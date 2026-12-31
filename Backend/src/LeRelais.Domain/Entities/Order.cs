using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Enums;

namespace LeRelais.Domain.Entities;

public class Order : ITenantEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Seller owns the order. TenantId is the seller's tenant.
    public Guid TenantId { get; set; }

    // The buyer's tenant — cross-reference, not tenant-scoped.
    public Guid BuyerTenantId { get; set; }

    public string OrderNumber { get; set; } = default!;
    public OrderStatus Status { get; set; } = OrderStatus.Draft;

    public string Currency { get; set; } = "USD";
    public decimal Subtotal { get; set; }
    public decimal Total { get; set; }

    public string? PurchaseOrderNumber { get; set; }
    public string? Notes { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PlacedAt { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }
    public DateTimeOffset? FulfilledAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }

    public ICollection<OrderLine> Lines { get; set; } = new List<OrderLine>();
}
