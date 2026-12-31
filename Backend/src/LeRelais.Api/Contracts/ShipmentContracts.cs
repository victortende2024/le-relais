namespace LeRelais.Api.Contracts;

public record AddCarrierRequest(string CarrierEmail, string? Notes);

public record CarrierSummaryDto(
    Guid Id, Guid CarrierTenantId, string CarrierName,
    string Status, DateTimeOffset CreatedAt);

public record CreateShipmentRequest(
    Guid OrderId, Guid CarrierTenantId,
    string PickupContactName, string PickupContactPhone, string PickupAddress,
    string DeliveryContactName, string DeliveryContactPhone, string DeliveryAddress,
    string? Notes);

public record DeliverRequest(string ProofName, string? ProofNote);

public record ReasonRequest(string Reason);

public record ShipmentSummaryDto(
    Guid Id, string ShipmentNumber, Guid OrderId, Guid CarrierTenantId,
    string CarrierName, string Status, string Method,
    string DeliveryContactName, string DeliveryAddress,
    DateTimeOffset CreatedAt, DateTimeOffset? DeliveredAt);

public record ShipmentDetailDto(
    Guid Id, string ShipmentNumber, Guid OrderId, string OrderNumber,
    Guid TenantId, string SellerName,
    Guid CarrierTenantId, string CarrierName,
    string Status, string Method,
    string PickupContactName, string PickupContactPhone, string PickupAddress,
    string DeliveryContactName, string DeliveryContactPhone, string DeliveryAddress,
    string? Notes,
    string? ProofOfDeliveryName, string? ProofOfDeliveryNote,
    DateTimeOffset CreatedAt, DateTimeOffset? CarrierAssignedAt,
    DateTimeOffset? PickedUpAt, DateTimeOffset? DeliveredAt,
    DateTimeOffset? FailedAt, DateTimeOffset? CancelledAt);

public record ShipmentHistoryDto(
    Guid Id, string FromStatus, string ToStatus,
    string ActorParty, string ChangedByRole,
    string? Reason, DateTimeOffset ChangedAt);
