using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Enums;

namespace LeRelais.Domain.Entities;

public class Shipment : ITenantEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Seller's tenant owns the shipment
    public Guid TenantId { get; set; }
    public Guid OrderId { get; set; }

    // Carrier tenant — required at creation in this MVP
    public Guid CarrierTenantId { get; set; }

    public string ShipmentNumber { get; set; } = default!;
    public ShipmentStatus Status { get; set; } = ShipmentStatus.Pending;
    public FulfillmentMethod Method { get; set; } = FulfillmentMethod.Carrier;

    // Pickup (seller's premises)
    public string PickupContactName { get; set; } = default!;
    public string PickupContactPhone { get; set; } = default!;
    public string PickupAddress { get; set; } = default!;

    // Delivery (buyer's address)
    public string DeliveryContactName { get; set; } = default!;
    public string DeliveryContactPhone { get; set; } = default!;
    public string DeliveryAddress { get; set; } = default!;

    public string? Notes { get; set; }

    // ePOD — minimal for Jan 3; photo/GPS/signature are Phase 2
    public string? ProofOfDeliveryName { get; set; }
    public string? ProofOfDeliveryNote { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CarrierAssignedAt { get; set; }
    public DateTimeOffset? PickedUpAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public DateTimeOffset? FailedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
}
