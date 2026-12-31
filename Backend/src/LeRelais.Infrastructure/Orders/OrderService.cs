using LeRelais.Domain.Entities;
using LeRelais.Domain.Enums;
using LeRelais.Domain.Orders;
using LeRelais.Domain.Shipments;
using LeRelais.Infrastructure.Inventory;
using LeRelais.Infrastructure.Invoices;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;


namespace LeRelais.Infrastructure.Orders;

public class OrderService : IOrderService
{
    private readonly AppDbContext _db;
    private readonly IInventoryService _inventory;
    private readonly ITenantProvider _tenant;
    private readonly IInvoiceService _invoices;

    public OrderService(AppDbContext db, IInventoryService inventory, ITenantProvider tenant, IInvoiceService invoices)
    {
        _db = db; _inventory = inventory; _tenant = tenant; _invoices = invoices;
    }

    public async Task<OrderResult> CreateDraftAsync(CreateDraftOrderCommand cmd, CancellationToken ct = default)
    {
        if (cmd.Lines is null || cmd.Lines.Count == 0)
            return OrderResult.Fail("Order must have at least one line.");

        // Load products from the seller's tenant (cross-tenant read for buyer).
        var productIds = cmd.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await _db.Products
            .IgnoreQueryFilters()
            .Where(p => p.TenantId == cmd.SellerTenantId && productIds.Contains(p.Id) && p.IsActive)
            .ToListAsync(ct);

        if (products.Count != productIds.Count)
            return OrderResult.Fail("One or more products are invalid or not sold by this seller.");

        var currency = products[0].UnitPrice.Currency;
        if (products.Any(p => p.UnitPrice.Currency != currency))
            return OrderResult.Fail("All lines in an order must share the same currency.");

        var orderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";

        var order = new Order
        {
            TenantId = cmd.SellerTenantId,
            BuyerTenantId = cmd.BuyerTenantId,
            OrderNumber = orderNumber,
            Status = OrderStatus.Draft,
            Currency = currency,
            PurchaseOrderNumber = cmd.PurchaseOrderNumber,
            Notes = cmd.Notes,
        };

        decimal subtotal = 0;
        foreach (var input in cmd.Lines)
        {
            var product = products.First(p => p.Id == input.ProductId);
            var lineTotal = product.UnitPrice.Amount * input.Quantity;
            order.Lines.Add(new OrderLine
            {
                TenantId = cmd.SellerTenantId,
                ProductId = product.Id,
                ProductSku = product.Sku,
                ProductName = product.Name,
                Quantity = input.Quantity,
                UnitPrice = product.UnitPrice.Amount,
                Currency = product.UnitPrice.Currency,
                LineTotal = lineTotal,
            });
            subtotal += lineTotal;
        }
        order.Subtotal = subtotal;
        order.Total = subtotal;

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);
        return OrderResult.Ok(order.Id);
    }

    public async Task<OrderResult> PlaceAsync(Guid orderId, Guid actorUserId, string actorRole, CancellationToken ct = default)
    {
        // Seller's tenant is the current tenant when this method is called by buyer? No — buyer's tenant.
        // We need the order to be found by buyer tenant. Use IgnoreQueryFilters and check BuyerTenantId.
        var currentTenantId = _tenant.TenantId
            ?? throw new InvalidOperationException("No tenant context.");

        var order = await _db.Orders
            .IgnoreQueryFilters()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.BuyerTenantId == currentTenantId, ct);

        if (order is null) return OrderResult.Fail("Order not found.");
        if (order.Status != OrderStatus.Draft) return OrderResult.Fail($"Cannot place an order in {order.Status} state.");
        if (!OrderStateMachine.CanTransition(order.Status, OrderStatus.Placed))
            return OrderResult.Fail("Transition not allowed.");

        // Reserve stock for each line. Track successful reservation IDs for rollback on partial failure.
        var reservationsMade = new List<(OrderLine line, Guid reservationId)>();

        foreach (var line in order.Lines)
        {
            // Find the seller's inventory item for this product at MAIN location.
            var item = await _db.InventoryItems
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(i => i.TenantId == order.TenantId
                                       && i.ProductId == line.ProductId
                                       && i.Location == "MAIN", ct);

            if (item is null)
            {
                await ReleaseMadeAsync(reservationsMade, ct);
                return OrderResult.Fail($"No inventory item for product {line.ProductSku}.");
            }

            var reserveResult = await _inventory.ReserveAsync(new ReserveCommand(
                 item.Id, line.ProductId, line.Quantity, order.Id,
                 IdempotencyKey: $"order-{order.Id}-line-{line.Id}",
                 TtlMinutes: 60,
                 StockOwnerTenantId: order.TenantId), ct);   // <-- seller's tenant

            if (!reserveResult.Success)
            {
                await ReleaseMadeAsync(reservationsMade, ct);
                return OrderResult.Fail($"Reserve failed for {line.ProductSku}: {reserveResult.Error}");
            }

            reservationsMade.Add((line, reserveResult.ReservationId!.Value));
        }

        foreach (var (line, resId) in reservationsMade)
            line.ReservationId = resId;

        order.Status = OrderStatus.Placed;
        order.PlacedAt = DateTimeOffset.UtcNow;

        _db.OrderStatusHistory.Add(new OrderStatusHistory
        {
            TenantId = order.TenantId,
            OrderId = order.Id,
            FromStatus = OrderStatus.Draft,
            ToStatus = OrderStatus.Placed,
            ChangedByUserId = actorUserId,
            ChangedByRole = actorRole,
        });

        await _db.SaveChangesAsync(ct);
        return OrderResult.Ok(order.Id);
    }

    public async Task<OrderResult> ConfirmAsync(Guid orderId, Guid actorUserId, string actorRole, CancellationToken ct = default)
    {
        var order = await _db.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);

        if (order is null) return OrderResult.Fail("Order not found.");
        if (!OrderStateMachine.CanTransition(order.Status, OrderStatus.Confirmed))
            return OrderResult.Fail($"Cannot confirm from {order.Status}.");

        // Idempotency — if an invoice already exists for this order, bail.
        var existingInvoice = await _db.Invoices.IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.OrderId == order.Id, ct);
        if (existingInvoice is not null)
            return OrderResult.Fail("Invoice already exists for this order.");

        // Prepare the invoice (adds to DbContext, no SaveChanges yet).
        await _invoices.PrepareInvoiceAsync(order, ct);

        var previous = order.Status;
        order.Status = OrderStatus.Confirmed;
        order.ConfirmedAt = DateTimeOffset.UtcNow;

        _db.OrderStatusHistory.Add(new OrderStatusHistory
        {
            TenantId = order.TenantId,
            OrderId = order.Id,
            FromStatus = previous,
            ToStatus = OrderStatus.Confirmed,
            ChangedByUserId = actorUserId,
            ChangedByRole = actorRole,
        });

        await _db.SaveChangesAsync(ct);  // commits invoice + counter + order + history atomically
        return OrderResult.Ok(order.Id);
    }

    public async Task<OrderResult> CancelAsync(Guid orderId, Guid actorUserId, string actorRole, string reason, CancellationToken ct = default)
    {
        var currentTenantId = _tenant.TenantId!.Value;
        var order = await _db.Orders
            .Include(o => o.Lines)
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => o.Id == orderId
                                   && (o.TenantId == currentTenantId || o.BuyerTenantId == currentTenantId), ct);

        if (order is null) return OrderResult.Fail("Order not found.");
        if (!OrderStateMachine.CanTransition(order.Status, OrderStatus.Cancelled))
            return OrderResult.Fail($"Cannot cancel from {order.Status}.");

        // Release any active reservations on the lines.
        foreach (var line in order.Lines.Where(l => l.ReservationId.HasValue))
        {
            await _inventory.ReleaseAsync(line.ReservationId!.Value, ct);
        }

        var previous = order.Status;
        order.Status = OrderStatus.Cancelled;
        order.CancelledAt = DateTimeOffset.UtcNow;

        _db.OrderStatusHistory.Add(new OrderStatusHistory
        {
            TenantId = order.TenantId,
            OrderId = order.Id,
            FromStatus = previous,
            ToStatus = OrderStatus.Cancelled,
            ChangedByUserId = actorUserId,
            ChangedByRole = actorRole,
            Reason = reason,
        });

        // Void any issued invoice for this order
        var invoice = await _db.Invoices.IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.OrderId == order.Id, ct);
        if (invoice is not null && invoice.Status == InvoiceStatus.Issued)
        {
            invoice.Status = InvoiceStatus.Voided;
            invoice.VoidedAt = DateTimeOffset.UtcNow;
        }

        // Cancel any active shipment when the order is cancelled.
        var activeShipment = await _db.Shipments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.OrderId == order.Id
                                   && s.Status != ShipmentStatus.Delivered
                                   && s.Status != ShipmentStatus.Cancelled
                                   && s.Status != ShipmentStatus.Failed, ct);
        if (activeShipment is not null && ShipmentStateMachine.CanTransition(activeShipment.Status, ShipmentStatus.Cancelled))
        {
            var prevShip = activeShipment.Status;
            activeShipment.Status = ShipmentStatus.Cancelled;
            activeShipment.CancelledAt = DateTimeOffset.UtcNow;
            _db.ShipmentStatusHistory.Add(new ShipmentStatusHistory
            {
                TenantId = activeShipment.TenantId,
                ShipmentId = activeShipment.Id,
                FromStatus = prevShip,
                ToStatus = ShipmentStatus.Cancelled,
                ChangedByUserId = actorUserId,
                ChangedByRole = actorRole,
                ActorParty = "Seller",
                Reason = $"Order cancelled: {reason}",
            });
        }

        await _db.SaveChangesAsync(ct);
        return OrderResult.Ok(order.Id);
    }

    private async Task ReleaseMadeAsync(List<(OrderLine line, Guid reservationId)> made, CancellationToken ct)
    {
        foreach (var (_, resId) in made)
            await _inventory.ReleaseAsync(resId, ct);
    }
}
