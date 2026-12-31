using System.Security.Claims;
using LeRelais.Api.Contracts;
using LeRelais.Domain.Entities;
using LeRelais.Domain.Enums;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Orders;
using LeRelais.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/orders")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IOrderService _orders;
    private readonly ITenantProvider _tenant;

    public OrdersController(AppDbContext db, IOrderService orders, ITenantProvider tenant)
    {
        _db = db; _orders = orders; _tenant = tenant;
    }

    private (Guid userId, string role) Actor()
    {
        var userId = _tenant.UserId!.Value;
        var role = User.FindFirst("role")?.Value ?? "Member";
        return (userId, role);
    }

    [HttpPost]
    public async Task<ActionResult> Create(CreateOrderRequest req)
    {
        var buyerTenantId = _tenant.TenantId!.Value;
        var result = await _orders.CreateDraftAsync(new CreateDraftOrderCommand(
            buyerTenantId, req.SellerTenantId,
            req.Lines.Select(l => new CreateOrderLineInput(l.ProductId, l.Quantity)).ToList(),
            req.PurchaseOrderNumber, req.Notes));

        if (!result.Success) return BadRequest(new { error = result.Error });
        return Ok(new { orderId = result.OrderId });
    }

    [HttpPost("{id}/place")]
    public async Task<ActionResult> Place(Guid id)
    {
        var (userId, role) = Actor();
        var result = await _orders.PlaceAsync(id, userId, role);
        return result.Success ? Ok(new { orderId = result.OrderId }) : BadRequest(new { error = result.Error });
    }

    [HttpPost("{id}/confirm")]
    public async Task<ActionResult> Confirm(Guid id)
    {
        var (userId, role) = Actor();
        var result = await _orders.ConfirmAsync(id, userId, role);
        return result.Success ? Ok(new { orderId = result.OrderId }) : BadRequest(new { error = result.Error });
    }

    [HttpPost("{id}/cancel")]
    public async Task<ActionResult> Cancel(Guid id, CancelOrderRequest req)
    {
        var (userId, role) = Actor();
        var result = await _orders.CancelAsync(id, userId, role, req.Reason);
        return result.Success ? Ok(new { orderId = result.OrderId }) : BadRequest(new { error = result.Error });
    }

    // Seller view — orders received (uses global tenant filter).
    [HttpGet("selling")]
    public async Task<ActionResult<List<OrderSummaryDto>>> Selling()
    {
        var orders = await _db.Orders
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var buyerIds = orders.Select(o => o.BuyerTenantId).Distinct().ToList();
        var buyers = await _db.Tenants
            .Where(t => buyerIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name);

        return Ok(orders.Select(o => new OrderSummaryDto(
            o.Id, o.OrderNumber, o.TenantId, o.BuyerTenantId,
            o.Status.ToString(), o.Currency, o.Total, o.CreatedAt, o.PlacedAt,
            buyers.GetValueOrDefault(o.BuyerTenantId, "Unknown buyer"))).ToList());
    }

    // Buyer view — orders placed (bypass filter, filter by BuyerTenantId).
    [HttpGet("buying")]
    public async Task<ActionResult<List<OrderSummaryDto>>> Buying()
    {
        var buyerTenantId = _tenant.TenantId!.Value;
        var orders = await _db.Orders
            .IgnoreQueryFilters()
            .Where(o => o.BuyerTenantId == buyerTenantId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var sellerIds = orders.Select(o => o.TenantId).Distinct().ToList();
        var sellers = await _db.Tenants
            .Where(t => sellerIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name);

        return Ok(orders.Select(o => new OrderSummaryDto(
            o.Id, o.OrderNumber, o.TenantId, o.BuyerTenantId,
            o.Status.ToString(), o.Currency, o.Total, o.CreatedAt, o.PlacedAt,
            sellers.GetValueOrDefault(o.TenantId, "Unknown seller"))).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderDetailDto>> Get(Guid id)
    {
        var order = await _db.Orders
            .IgnoreQueryFilters()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null) return NotFound();

        var currentTenant = _tenant.TenantId!.Value;
        if (order.TenantId != currentTenant && order.BuyerTenantId != currentTenant)
            return Forbid();

        var seller = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == order.TenantId);
        var buyer = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == order.BuyerTenantId);

        var invoice = await _db.Invoices
                     .IgnoreQueryFilters()
                     .Where(i => i.OrderId == order.Id)
                     .Select(i => new { i.Id, i.Status })
                     .FirstOrDefaultAsync();

        var shipment = await _db.Shipments
                        .IgnoreQueryFilters()
                        .Where(s => s.OrderId == order.Id
                                 && s.Status != ShipmentStatus.Cancelled
                                 && s.Status != ShipmentStatus.Failed)
                        .Select(s => new { s.Id, s.ShipmentNumber, s.Status })
                        .FirstOrDefaultAsync();

        return Ok(new OrderDetailDto(
            order.Id, order.OrderNumber, order.TenantId, order.BuyerTenantId,
            order.Status.ToString(), order.Currency, order.Subtotal, order.Total,
            order.PurchaseOrderNumber, order.Notes,
            order.CreatedAt, order.PlacedAt, order.ConfirmedAt, order.FulfilledAt, order.CancelledAt,
            order.Lines.Select(l => new OrderLineDto(l.Id, l.ProductId, l.ProductSku, l.ProductName,
                l.Quantity, l.UnitPrice, l.LineTotal, l.ReservationId)).ToList(),
            seller?.Name ?? "Unknown seller",
            buyer?.Name ?? "Unknown buyer",
            invoice?.Id,
            invoice?.Status.ToString(),
            shipment?.Id,
            shipment?.Status.ToString(),
            shipment?.ShipmentNumber));
    }

    [HttpGet("{id}/history")]
    public async Task<ActionResult<List<OrderHistoryDto>>> History(Guid id)
    {
        var rows = await _db.OrderStatusHistory
            .IgnoreQueryFilters()
            .Where(h => h.OrderId == id)
            .OrderBy(h => h.ChangedAt)
            .Select(h => new OrderHistoryDto(h.Id, h.FromStatus.ToString(), h.ToStatus.ToString(),
                h.ChangedByUserId, h.ChangedByRole, h.Reason, h.ChangedAt))
            .ToListAsync();
        return Ok(rows);
    }
}
