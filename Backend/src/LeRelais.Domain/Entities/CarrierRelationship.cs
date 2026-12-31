using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Enums;

namespace LeRelais.Domain.Entities;

/// <summary>
/// A seller's trusted carrier. Sellers add a carrier by email before they can
/// assign shipments to them. Not tenant-filtered on the carrier side — a carrier
/// must see all sellers who have added them.
/// </summary>
public class CarrierRelationship
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }               // seller
    public Guid CarrierTenantId { get; set; }        // carrier
    public CarrierRelationshipStatus Status { get; set; } = CarrierRelationshipStatus.Active;
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
