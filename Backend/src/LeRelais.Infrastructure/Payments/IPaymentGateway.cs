using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Enums;

namespace LeRelais.Infrastructure.Payments;

public record GatewayPaymentRequest(
    string Reference,
    decimal Amount,
    string Currency,
    PaymentMethod Method,
    string Description,
    string ReturnUrl,
    string ResultUrl);

public record GatewayInitiateResult(
    bool Success,
    string? RedirectUrl,
    string? Instructions,
    string? GatewayReference,
    string? Error);

public record GatewayVerifyResult(
    bool Verified,
    PaymentStatus Status,
    string? FailureReason);

/// <summary>
/// The seam for payment providers. Paynow (real) and PaynowGatewayStub (demo)
/// both implement this. PaymentService never touches Paynow directly.
/// </summary>
public interface IPaymentGateway
{
    string ProviderName { get; }
    Task<GatewayInitiateResult> InitiateAsync(GatewayPaymentRequest request, CancellationToken ct);
    Task<GatewayVerifyResult> VerifyAsync(string reference, CancellationToken ct);
}
