using System.Data;
using LeRelais.Domain.Entities;
using LeRelais.Domain.Enums;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Infrastructure.Inventory;

public class InventoryService : IInventoryService
{
    private readonly AppDbContext _db;
    private readonly ITenantProvider _tenant;

    public InventoryService(AppDbContext db, ITenantProvider tenant)
    {
        _db = db; _tenant = tenant;
    }

    public async Task<ReserveResult> ReserveAsync(ReserveCommand cmd, CancellationToken ct = default)
    {
        if (cmd.Quantity <= 0)
            return ReserveResult.Fail("Quantity must be positive.");

        var tenantId = cmd.StockOwnerTenantId ?? _tenant.TenantId
            ?? throw new InvalidOperationException("No tenant context.");

        await using var tx = await _db.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var existing = await _db.StockReservations
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.IdempotencyKey == cmd.IdempotencyKey
                                    && r.TenantId == tenantId, ct);
        if (existing is not null)
        {
            await tx.RollbackAsync(ct);
            return existing.Status == ReservationStatus.Active
                ? ReserveResult.Ok(existing.Id)
                : ReserveResult.Fail($"Reservation is {existing.Status}.");
        }

        var reservation = new StockReservation
        {
            TenantId = tenantId,
            InventoryItemId = cmd.InventoryItemId,
            ProductId = cmd.ProductId,
            Quantity = cmd.Quantity,
            OrderId = cmd.OrderId,
            Status = ReservationStatus.Active,
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(cmd.TtlMinutes),
            IdempotencyKey = cmd.IdempotencyKey,
        };
        _db.StockReservations.Add(reservation);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            await tx.RollbackAsync(ct);
            var winner = await _db.StockReservations
                .IgnoreQueryFilters()
                .FirstAsync(r => r.IdempotencyKey == cmd.IdempotencyKey && r.TenantId == tenantId, ct);
            return ReserveResult.Ok(winner.Id);
        }

        var affected = await _db.InventoryItems
            .IgnoreQueryFilters()
            .Where(i => i.Id == cmd.InventoryItemId
                     && i.TenantId == tenantId
                     && i.OnHand - i.Reserved >= cmd.Quantity)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.Reserved, i => i.Reserved + cmd.Quantity)
                .SetProperty(i => i.UpdatedAt, _ => DateTimeOffset.UtcNow), ct);

        if (affected == 0)
        {
            await tx.RollbackAsync(ct);
            return ReserveResult.Fail("Insufficient stock.");
        }

        _db.StockLedgerEntries.Add(new StockLedgerEntry
        {
            TenantId = tenantId,
            InventoryItemId = cmd.InventoryItemId,
            ProductId = cmd.ProductId,
            Type = StockMovementType.Reserve,
            OnHandDelta = 0,
            ReservedDelta = cmd.Quantity,
            Reference = cmd.OrderId.ToString(),
        });

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ReserveResult.Ok(reservation.Id);
    }

    public async Task<bool> CommitAsync(Guid reservationId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var ok = await CommitCoreAsync(reservationId, ct);
        if (!ok) { await tx.RollbackAsync(ct); return false; }
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    /// <summary>
    /// Does not manage the transaction and does not call SaveChanges.
    /// The caller is expected to be inside a transaction and to call
    /// SaveChanges itself. Used by PaymentService to commit stock
    /// atomically with the payment and invoice updates.
    /// </summary>
    public async Task<bool> CommitCoreAsync(Guid reservationId, CancellationToken ct)
    {
        var reservation = await _db.StockReservations
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.Id == reservationId && r.Status == ReservationStatus.Active, ct);
        if (reservation is null) return false;

        await _db.InventoryItems
            .IgnoreQueryFilters()
            .Where(i => i.Id == reservation.InventoryItemId && i.TenantId == reservation.TenantId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.OnHand, i => i.OnHand - reservation.Quantity)
                .SetProperty(i => i.Reserved, i => i.Reserved - reservation.Quantity)
                .SetProperty(i => i.UpdatedAt, _ => DateTimeOffset.UtcNow), ct);

        reservation.Status = ReservationStatus.Committed;
        reservation.ClosedAt = DateTimeOffset.UtcNow;

        _db.StockLedgerEntries.Add(new StockLedgerEntry
        {
            TenantId = reservation.TenantId,
            InventoryItemId = reservation.InventoryItemId,
            ProductId = reservation.ProductId,
            Type = StockMovementType.Commit,
            OnHandDelta = -reservation.Quantity,
            ReservedDelta = -reservation.Quantity,
            Reference = reservation.OrderId.ToString(),
        });

        return true;
    }

    public async Task<bool> ReleaseAsync(Guid reservationId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var reservation = await _db.StockReservations
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.Id == reservationId && r.Status == ReservationStatus.Active, ct);
        if (reservation is null) { await tx.RollbackAsync(ct); return false; }

        await _db.InventoryItems
            .IgnoreQueryFilters()
            .Where(i => i.Id == reservation.InventoryItemId && i.TenantId == reservation.TenantId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.Reserved, i => i.Reserved - reservation.Quantity)
                .SetProperty(i => i.UpdatedAt, _ => DateTimeOffset.UtcNow), ct);

        reservation.Status = ReservationStatus.Released;
        reservation.ClosedAt = DateTimeOffset.UtcNow;

        _db.StockLedgerEntries.Add(new StockLedgerEntry
        {
            TenantId = reservation.TenantId,
            InventoryItemId = reservation.InventoryItemId,
            ProductId = reservation.ProductId,
            Type = StockMovementType.Release,
            OnHandDelta = 0,
            ReservedDelta = -reservation.Quantity,
            Reference = reservation.OrderId.ToString(),
        });

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627);
}
