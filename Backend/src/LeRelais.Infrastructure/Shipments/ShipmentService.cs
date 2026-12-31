using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Entities;
using LeRelais.Domain.Enums;
using LeRelais.Domain.Shipments;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Infrastructure.Shipments;

public class ShipmentService : IShipmentService
{
    private readonly AppDbContext _db;
    private readonly ITenantProvider _tenant;

    public ShipmentService(AppDbContext db, ITenantProvider tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<ShipmentResult> CreateAsync(CreateShipmentCommand cmd, Guid actorUserId, string actorRole, CancellationToken ct = default)
    {
        var order = await _db.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == cmd.OrderId && o.TenantId == cmd.SellerTenantId, ct);
        if (order is null) return ShipmentResult.Fail("Order not found in your tenant.");
        if (order.Status != OrderStatus.Confirmed)
            return ShipmentResult.Fail($"Order must be Confirmed to ship. Current status: {order.Status}.");

        var existingShipment = await _db.Shipments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.OrderId == order.Id
                && s.Status != ShipmentStatus.Cancelled
                && s.Status != ShipmentStatus.Failed, ct);
        if (existingShipment is not null)
            return ShipmentResult.Fail($"An active shipment already exists: {existingShipment.ShipmentNumber}.");

        var relationship = await _db.CarrierRelationships
            .FirstOrDefaultAsync(r => r.TenantId == cmd.SellerTenantId
                                   && r.CarrierTenantId == cmd.CarrierTenantId
                                   && r.Status == CarrierRelationshipStatus.Active, ct);
        if (relationship is null)
            return ShipmentResult.Fail("Carrier is not in your carrier list. Add them first.");

        var shipmentNumber = $"SHP-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpper()}";

        var shipment = new Shipment
        {
            TenantId = cmd.SellerTenantId,
            OrderId = order.Id,
            CarrierTenantId = cmd.CarrierTenantId,
            ShipmentNumber = shipmentNumber,
            Status = ShipmentStatus.Pending,
            Method = FulfillmentMethod.Carrier,
            PickupContactName = cmd.PickupContactName,
            PickupContactPhone = cmd.PickupContactPhone,
            PickupAddress = cmd.PickupAddress,
            DeliveryContactName = cmd.DeliveryContactName,
            DeliveryContactPhone = cmd.DeliveryContactPhone,
            DeliveryAddress = cmd.DeliveryAddress,
            Notes = cmd.Notes,
        };

        _db.Shipments.Add(shipment);
        _db.ShipmentStatusHistory.Add(new ShipmentStatusHistory
        {
            TenantId = cmd.SellerTenantId,
            ShipmentId = shipment.Id,
            FromStatus = ShipmentStatus.Pending,
            ToStatus = ShipmentStatus.Pending,
            ChangedByUserId = actorUserId,
            ChangedByRole = actorRole,
            ActorParty = "Seller",
            Reason = "Shipment created, awaiting carrier acceptance.",
        });

        await _db.SaveChangesAsync(ct);
        return ShipmentResult.Ok(shipment.Id);
    }

    public Task<ShipmentResult> AcceptAsync(Guid shipmentId, Guid actorUserId, string actorRole, CancellationToken ct = default)
        => TransitionAsCarrierAsync(shipmentId, ShipmentStatus.CarrierAssigned, actorUserId, actorRole, null, ct);

    public Task<ShipmentResult> PickupAsync(Guid shipmentId, Guid actorUserId, string actorRole, CancellationToken ct = default)
        => TransitionAsCarrierAsync(shipmentId, ShipmentStatus.PickedUp, actorUserId, actorRole, null, ct);

    public async Task<ShipmentResult> DeliverAsync(Guid shipmentId, string proofName, string? proofNote, Guid actorUserId, string actorRole, CancellationToken ct = default)
    {
        var shipment = await _db.Shipments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == shipmentId
                                   && s.CarrierTenantId == CurrentTenantId, ct);
        if (shipment is null) return ShipmentResult.Fail("Shipment not found for your carrier tenant.");
        if (!ShipmentStateMachine.CanTransition(shipment.Status, ShipmentStatus.Delivered))
            return ShipmentResult.Fail($"Cannot deliver from {shipment.Status}.");

        var previous = shipment.Status;
        shipment.Status = ShipmentStatus.Delivered;
        shipment.DeliveredAt = DateTimeOffset.UtcNow;
        shipment.ProofOfDeliveryName = proofName;
        shipment.ProofOfDeliveryNote = proofNote;

        _db.ShipmentStatusHistory.Add(new ShipmentStatusHistory
        {
            TenantId = shipment.TenantId,
            ShipmentId = shipment.Id,
            FromStatus = previous,
            ToStatus = ShipmentStatus.Delivered,
            ChangedByUserId = actorUserId,
            ChangedByRole = actorRole,
            ActorParty = "Carrier",
            Reason = $"Delivered to {proofName}.",
        });

        // Deliver completes the order → Fulfilled.
        var order = await _db.Orders
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => o.Id == shipment.OrderId, ct);
        if (order is not null && order.Status == OrderStatus.Confirmed)
        {
            order.Status = OrderStatus.Fulfilled;
            order.FulfilledAt = DateTimeOffset.UtcNow;
            _db.OrderStatusHistory.Add(new OrderStatusHistory
            {
                TenantId = order.TenantId,
                OrderId = order.Id,
                FromStatus = OrderStatus.Confirmed,
                ToStatus = OrderStatus.Fulfilled,
                ChangedByUserId = actorUserId,
                ChangedByRole = actorRole,
                Reason = $"Shipment {shipment.ShipmentNumber} delivered.",
            });
        }

        await _db.SaveChangesAsync(ct);
        return ShipmentResult.Ok(shipment.Id);
    }

    public async Task<ShipmentResult> FailAsync(Guid shipmentId, string reason, Guid actorUserId, string actorRole, CancellationToken ct = default)
        => await TransitionAsCarrierAsync(shipmentId, ShipmentStatus.Failed, actorUserId, actorRole, reason, ct);

    public async Task<ShipmentResult> CancelAsync(Guid shipmentId, string reason, Guid actorUserId, string actorRole, CancellationToken ct = default)
    {
        var shipment = await _db.Shipments.FirstOrDefaultAsync(s => s.Id == shipmentId, ct);
        if (shipment is null) return ShipmentResult.Fail("Shipment not found.");
        if (!ShipmentStateMachine.CanTransition(shipment.Status, ShipmentStatus.Cancelled))
            return ShipmentResult.Fail($"Cannot cancel from {shipment.Status}.");

        var previous = shipment.Status;
        shipment.Status = ShipmentStatus.Cancelled;
        shipment.CancelledAt = DateTimeOffset.UtcNow;

        _db.ShipmentStatusHistory.Add(new ShipmentStatusHistory
        {
            TenantId = shipment.TenantId,
            ShipmentId = shipment.Id,
            FromStatus = previous,
            ToStatus = ShipmentStatus.Cancelled,
            ChangedByUserId = actorUserId,
            ChangedByRole = actorRole,
            ActorParty = "Seller",
            Reason = reason,
        });

        await _db.SaveChangesAsync(ct);
        return ShipmentResult.Ok(shipment.Id);
    }

    private async Task<ShipmentResult> TransitionAsCarrierAsync(Guid shipmentId, ShipmentStatus to, Guid actorUserId, string actorRole, string? reason, CancellationToken ct)
    {
        var shipment = await _db.Shipments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == shipmentId
                                   && s.CarrierTenantId == CurrentTenantId, ct);
        if (shipment is null) return ShipmentResult.Fail("Shipment not found for your carrier tenant.");
        if (!ShipmentStateMachine.CanTransition(shipment.Status, to))
            return ShipmentResult.Fail($"Cannot transition from {shipment.Status} to {to}.");

        var previous = shipment.Status;
        shipment.Status = to;

        var now = DateTimeOffset.UtcNow;
        if (to == ShipmentStatus.CarrierAssigned) shipment.CarrierAssignedAt = now;
        if (to == ShipmentStatus.PickedUp) shipment.PickedUpAt = now;
        if (to == ShipmentStatus.Failed) shipment.FailedAt = now;

        _db.ShipmentStatusHistory.Add(new ShipmentStatusHistory
        {
            TenantId = shipment.TenantId,
            ShipmentId = shipment.Id,
            FromStatus = previous,
            ToStatus = to,
            ChangedByUserId = actorUserId,
            ChangedByRole = actorRole,
            ActorParty = "Carrier",
            Reason = reason,
        });

        await _db.SaveChangesAsync(ct);
        return ShipmentResult.Ok(shipment.Id);
    }

    private Guid CurrentTenantId => _tenant.TenantId
        ?? throw new InvalidOperationException("No tenant context.");
}
