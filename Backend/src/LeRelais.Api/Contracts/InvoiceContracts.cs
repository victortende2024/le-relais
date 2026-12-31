namespace LeRelais.Api.Contracts;

public record InvoiceSummaryDto(
    Guid Id, string InvoiceNumber, Guid OrderId,
    string Status, string Currency, decimal Total,
    DateTimeOffset IssueDate,
    string CounterpartyName,
    string FiscalStatus);

public record InvoiceDetailDto(
    Guid Id, string InvoiceNumber, Guid OrderId, string OrderNumber,
    Guid TenantId, Guid BuyerTenantId,
    string SellerName, string? SellerAddress, string? SellerTaxId,
    string BuyerName, string? BuyerAddress, string? BuyerTaxId,
    string Status, string Currency, string BaseCurrency,
    decimal Subtotal, decimal TaxAmount, decimal Total,
    string? PurchaseOrderNumber, string? Notes,
    DateTimeOffset IssueDate, DateTimeOffset? DueDate,
    DateTimeOffset CreatedAt, DateTimeOffset? PaidAt, DateTimeOffset? VoidedAt,
    string FiscalStatus,
    string? FiscalDeviceSerial, string? ReceiptGlobalNo, int? FiscalDayNo,
    string? QrCodeUrl, DateTimeOffset? FiscalSubmittedAt,
    List<InvoiceLineDto> Lines);

public record InvoiceLineDto(
    Guid Id, string ProductSku, string ProductName, string UnitOfMeasure,
    int Quantity, decimal UnitPrice, decimal LineTotal,
    decimal TaxRate, decimal TaxAmount);
