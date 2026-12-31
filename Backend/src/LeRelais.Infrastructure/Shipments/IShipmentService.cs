using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace LeRelais.Infrastructure.Shipments;

public record CreateShipmentCommand(
    Guid SellerTenantId,
    Guid OrderId,
    Guid CarrierTenantId,
    string PickupContactName,
    string PickupContactPhone,
    string PickupAddress,
    string DeliveryContactName,
    string DeliveryContactPhone,
    string DeliveryAddress,
    string? Notes);

public record ShipmentResult(bool Success, Guid? ShipmentId, string? Error)
{
    public static ShipmentResult Ok(Guid id) => new(true, id, null);
    public static ShipmentResult Fail(string err) => new(false, null, err);
}

public interface IShipmentService
{
    Task<ShipmentResult> CreateAsync(CreateShipmentCommand cmd, Guid actorUserId, string actorRole, CancellationToken ct = default);
    Task<ShipmentResult> AcceptAsync(Guid shipmentId, Guid actorUserId, string actorRole, CancellationToken ct = default);
    Task<ShipmentResult> PickupAsync(Guid shipmentId, Guid actorUserId, string actorRole, CancellationToken ct = default);
    Task<ShipmentResult> DeliverAsync(Guid shipmentId, string proofName, string? proofNote, Guid actorUserId, string actorRole, CancellationToken ct = default);
    Task<ShipmentResult> FailAsync(Guid shipmentId, string reason, Guid actorUserId, string actorRole, CancellationToken ct = default);
    Task<ShipmentResult> CancelAsync(Guid shipmentId, string reason, Guid actorUserId, string actorRole, CancellationToken ct = default);
}
