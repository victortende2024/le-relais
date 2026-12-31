using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LeRelais.Infrastructure.Orders;

public record CreateOrderLineInput(Guid ProductId, int Quantity);

public record CreateDraftOrderCommand(
    Guid BuyerTenantId,
    Guid SellerTenantId,
    IReadOnlyList<CreateOrderLineInput> Lines,
    string? PurchaseOrderNumber,
    string? Notes);

public record OrderResult(bool Success, Guid? OrderId, string? Error)
{
    public static OrderResult Ok(Guid id) => new(true, id, null);
    public static OrderResult Fail(string error) => new(false, null, error);
}

public interface IOrderService
{
    Task<OrderResult> CreateDraftAsync(CreateDraftOrderCommand cmd, CancellationToken ct = default);
    Task<OrderResult> PlaceAsync(Guid orderId, Guid actorUserId, string actorRole, CancellationToken ct = default);
    Task<OrderResult> ConfirmAsync(Guid orderId, Guid actorUserId, string actorRole, CancellationToken ct = default);
    Task<OrderResult> CancelAsync(Guid orderId, Guid actorUserId, string actorRole, string reason, CancellationToken ct = default);
}
