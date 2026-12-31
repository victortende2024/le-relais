using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using LeRelais.Domain.Enums;

namespace LeRelais.Infrastructure.Payments;

public class PaynowGatewayStub : IPaymentGateway
{
    private sealed class StubState
    {
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
        public string? FailureReason { get; set; }
    }

    private readonly ConcurrentDictionary<string, StubState> _states = new();

    public string ProviderName => "Paynow (stub)";

    public Task<GatewayInitiateResult> InitiateAsync(GatewayPaymentRequest req, CancellationToken ct)
    {
        _states[req.Reference] = new StubState { Status = PaymentStatus.Pending };

        var methodLabel = req.Method switch
        {
            PaymentMethod.EcoCash => "EcoCash USSD prompt",
            PaymentMethod.OneMoney => "OneMoney USSD prompt",
            _ => req.Method.ToString()
        };

        return Task.FromResult(new GatewayInitiateResult(
            Success: true,
            RedirectUrl: $"https://stub.paynow.local/pay/{req.Reference}",
            Instructions: $"Simulated {methodLabel} for {req.Currency} {req.Amount:F2}. In production the user would approve on their phone.",
            GatewayReference: $"STUB-{req.Reference}",
            Error: null));
    }

    public Task<GatewayVerifyResult> VerifyAsync(string reference, CancellationToken ct)
    {
        if (!_states.TryGetValue(reference, out var state))
            return Task.FromResult(new GatewayVerifyResult(false, PaymentStatus.Pending, "Unknown reference."));

        return Task.FromResult(new GatewayVerifyResult(
            Verified: state.Status == PaymentStatus.Succeeded,
            Status: state.Status,
            FailureReason: state.FailureReason));
    }

    /// <summary>Demo-only: simulate the gateway sending us a callback.</summary>
    public void SimulateOutcome(string reference, bool success, string? failureReason = null)
    {
        if (!_states.TryGetValue(reference, out var state))
        {
            state = new StubState();
            _states[reference] = state;
        }
        state.Status = success ? PaymentStatus.Succeeded : PaymentStatus.Failed;
        state.FailureReason = success ? null : (failureReason ?? "Simulated decline");
    }
}
