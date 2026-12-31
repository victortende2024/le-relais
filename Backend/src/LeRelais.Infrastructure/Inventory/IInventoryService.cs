using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LeRelais.Infrastructure.Inventory;

public record ReserveCommand(
    Guid InventoryItemId,
    Guid ProductId,
    int Quantity,
    Guid OrderId,
    string IdempotencyKey,
    int TtlMinutes = 30,
     Guid? StockOwnerTenantId = null);

public record ReserveResult(bool Success, Guid? ReservationId, string? Error)
{
    public static ReserveResult Ok(Guid id) => new(true, id, null);
    public static ReserveResult Fail(string error) => new(false, null, error);
}

public interface IInventoryService
{
    Task<ReserveResult> ReserveAsync(ReserveCommand cmd, CancellationToken ct = default);
    Task<bool> CommitAsync(Guid reservationId, CancellationToken ct = default);
    Task<bool> ReleaseAsync(Guid reservationId, CancellationToken ct = default);
    Task<bool> CommitCoreAsync(Guid reservationId, CancellationToken ct);
}
