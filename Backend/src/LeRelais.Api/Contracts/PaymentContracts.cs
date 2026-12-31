namespace LeRelais.Api.Contracts;

public record InitiatePaymentRequest(Guid InvoiceId, string Method);

public record InitiatePaymentResponse(
    bool Success,
    Guid? PaymentId,
    string? Reference,
    string? RedirectUrl,
    string? Instructions,
    string? Error);

public record SimulatePaymentRequest(string Outcome);

public record PaymentSummaryDto(
    Guid Id, string Reference, string Status, string Method,
    decimal Amount, string Currency,
    DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt,
    string? FailureReason);
