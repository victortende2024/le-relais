using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Enums;

namespace LeRelais.Infrastructure.Payments;

public record InitiatePaymentCommand(Guid InvoiceId, PaymentMethod Method);

public record InitiatePaymentResult(
    bool Success,
    Guid? PaymentId,
    string? Reference,
    string? RedirectUrl,
    string? Instructions,
    string? Error)
{
    public static InitiatePaymentResult Ok(Guid id, string reference, string? redirectUrl, string? instructions) =>
        new(true, id, reference, redirectUrl, instructions, null);
    public static InitiatePaymentResult Fail(string error) =>
        new(false, null, null, null, null, error);
}

public record CompletePaymentResult(bool Success, string? Error)
{
    public static CompletePaymentResult Ok() => new(true, null);
    public static CompletePaymentResult Fail(string error) => new(false, error);
}

public interface IPaymentService
{
    Task<InitiatePaymentResult> InitiateAsync(InitiatePaymentCommand cmd, CancellationToken ct = default);
    Task<CompletePaymentResult> CompleteAsync(Guid paymentId, CancellationToken ct = default);
}
