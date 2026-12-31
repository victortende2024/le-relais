using LeRelais.Api.Contracts;
using LeRelais.Domain.Entities;
using LeRelais.Domain.Enums;
using LeRelais.Domain.ValueObjects;
using LeRelais.Infrastructure.Inventory;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/inventory")]
public class InventoryController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IInventoryService _inventory;
    private readonly ITenantProvider _tenant;

    public InventoryController(AppDbContext db, IInventoryService inventory, ITenantProvider tenant)
    {
        _db = db; _inventory = inventory; _tenant = tenant;
    }

    [HttpPost("products")]
    public async Task<ActionResult<ProductResponse>> CreateProduct(CreateProductRequest req)
    {
        var tenantId = _tenant.TenantId!.Value;
        var product = new Product
        {
            TenantId = tenantId,
            Sku = req.Sku,
            Name = req.Name,
            Description = req.Description,
            UnitPrice = new Money(req.UnitPrice, req.Currency),
            UnitOfMeasure = req.UnitOfMeasure,
        };
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        return Ok(new ProductResponse(product.Id, product.Sku, product.Name, product.Description,
            product.UnitPrice.Amount, product.UnitPrice.Currency, product.UnitOfMeasure, 0, 0, 0));
    }

    [HttpPost("receive")]
    public async Task<ActionResult> ReceiveStock(ReceiveStockRequest req)
    {
        var tenantId = _tenant.TenantId!.Value;
        var item = await _db.InventoryItems
            .FirstOrDefaultAsync(i => i.ProductId == req.ProductId && i.Location == req.Location);
        if (item is null)
        {
            item = new InventoryItem
            {
                TenantId = tenantId,
                ProductId = req.ProductId,
                Location = req.Location,
                OnHand = req.Quantity,
            };
            _db.InventoryItems.Add(item);
        }
        else
        {
            item.OnHand += req.Quantity;
            item.UpdatedAt = DateTimeOffset.UtcNow;
        }
        _db.StockLedgerEntries.Add(new StockLedgerEntry
        {
            TenantId = tenantId,
            InventoryItemId = item.Id,
            ProductId = req.ProductId,
            Type = StockMovementType.Receipt,
            OnHandDelta = req.Quantity,
            ReservedDelta = 0,
        });
        await _db.SaveChangesAsync();
        return Ok(new { itemId = item.Id, onHand = item.OnHand, reserved = item.Reserved });
    }

    [HttpGet("products/{productId}/stock")]
    public async Task<ActionResult> GetStock(Guid productId)
    {
        var items = await _db.InventoryItems
            .Where(i => i.ProductId == productId)
            .Select(i => new {
                i.Id,
                i.Location,
                i.OnHand,
                i.Reserved,
                AvailableToPromise = i.OnHand - i.Reserved
            })
            .ToListAsync();
        return Ok(items);
    }

    [HttpPost("reserve")]
    public async Task<ActionResult<ReserveResponse>> Reserve(ReserveRequest req)
    {
        var result = await _inventory.ReserveAsync(new ReserveCommand(
            req.InventoryItemId, req.ProductId, req.Quantity,
            req.OrderId, req.IdempotencyKey, req.TtlMinutes));
        return Ok(new ReserveResponse(result.Success, result.ReservationId, result.Error));
    }

    [HttpPost("reservations/{id}/commit")]
    public async Task<ActionResult> Commit(Guid id) =>
        Ok(new { committed = await _inventory.CommitAsync(id) });

    [HttpPost("reservations/{id}/release")]
    public async Task<ActionResult> Release(Guid id) =>
        Ok(new { released = await _inventory.ReleaseAsync(id) });
}
