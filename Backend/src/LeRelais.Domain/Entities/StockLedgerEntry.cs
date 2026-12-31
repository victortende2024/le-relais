using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Enums;

namespace LeRelais.Domain.Entities;

public class StockLedgerEntry : ITenantEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid InventoryItemId { get; set; }
    public Guid ProductId { get; set; }
    public StockMovementType Type { get; set; }
    public int OnHandDelta { get; set; }
    public int ReservedDelta { get; set; }
    public string? Reference { get; set; }
    public string? Reason { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
