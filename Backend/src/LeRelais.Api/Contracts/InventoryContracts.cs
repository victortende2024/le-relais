namespace LeRelais.Api.Contracts;

public record CreateProductRequest(
    string Sku, string Name, string? Description,
    decimal UnitPrice, string Currency, string UnitOfMeasure = "EA");

public record ProductResponse(
    Guid Id, string Sku, string Name, string? Description,
    decimal UnitPrice, string Currency, string UnitOfMeasure,
    int OnHand, int Reserved, int AvailableToPromise);

public record ReceiveStockRequest(Guid ProductId, string Location, int Quantity);

public record ReserveRequest(
    Guid InventoryItemId, Guid ProductId, int Quantity,
    Guid OrderId, string IdempotencyKey, int TtlMinutes = 30);

public record ReserveResponse(bool Success, Guid? ReservationId, string? Error);
