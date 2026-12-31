using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Enums;

namespace LeRelais.Domain.Entities;

public class ShipmentStatusHistory : ITenantEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }                 // seller's tenant
    public Guid ShipmentId { get; set; }

    public ShipmentStatus FromStatus { get; set; }
    public ShipmentStatus ToStatus { get; set; }

    public Guid ChangedByUserId { get; set; }
    public string ChangedByRole { get; set; } = default!;      // "Owner", "Member", ...
    public string ActorParty { get; set; } = default!;         // "Seller" or "Carrier"
    public string? Reason { get; set; }

    public DateTimeOffset ChangedAt { get; set; } = DateTimeOffset.UtcNow;
}
