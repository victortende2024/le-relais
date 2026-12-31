using LeRelais.Domain.Entities;
using System.Net.NetworkInformation;
using LeRelais.Domain.Enums;


namespace LeRelais.Api.Contracts;

public record CreateOrderLineDto(Guid ProductId, int Quantity);

public record CreateOrderRequest(
    Guid SellerTenantId,
    List<CreateOrderLineDto> Lines,
    string? PurchaseOrderNumber,
    string? Notes);

public record CancelOrderRequest(string Reason);

public record OrderSummaryDto(
    Guid Id, string OrderNumber, Guid TenantId, Guid BuyerTenantId,
    string Status, string Currency, decimal Total,
    DateTimeOffset CreatedAt, DateTimeOffset? PlacedAt,
    string CounterpartyName);

public record OrderDetailDto(
    Guid Id, string OrderNumber, Guid TenantId, Guid BuyerTenantId,
    string Status, string Currency, decimal Subtotal, decimal Total,
    string? PurchaseOrderNumber, string? Notes,
    DateTimeOffset CreatedAt, DateTimeOffset? PlacedAt, DateTimeOffset? ConfirmedAt,
    DateTimeOffset? FulfilledAt, DateTimeOffset? CancelledAt,
    List<OrderLineDto> Lines,
    string SellerName, string BuyerName,
    Guid? InvoiceId, string? InvoiceStatus,
    Guid? ShipmentId, string? ShipmentStatus, string? ShipmentNumber);

public record OrderLineDto(
    Guid Id, Guid ProductId, string ProductSku, string ProductName,
    int Quantity, decimal UnitPrice, decimal LineTotal, Guid? ReservationId);

public record OrderHistoryDto(
    Guid Id, string FromStatus, string ToStatus,
    Guid ChangedByUserId, string ChangedByRole, string? Reason,
    DateTimeOffset ChangedAt);

public record CatalogItemDto(
    Guid ProductId, Guid SellerTenantId, string SellerName,
    string Sku, string Name, decimal UnitPrice, string Currency,
    int AvailableToPromise);
