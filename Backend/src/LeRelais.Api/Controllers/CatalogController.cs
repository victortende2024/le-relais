using LeRelais.Api.Contracts;
using LeRelais.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/catalog")]
public class CatalogController : ControllerBase
{
    private readonly AppDbContext _db;
    public CatalogController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<CatalogItemDto>>> Browse([FromQuery] string? search)
    {
        var q = _db.Products.IgnoreQueryFilters().Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(p => p.Name.Contains(s) || p.Sku.Contains(s));
        }

        var products = await q.OrderBy(p => p.Name).Take(100).ToListAsync();
        var sellerIds = products.Select(p => p.TenantId).Distinct().ToList();
        var sellers = await _db.Tenants.IgnoreQueryFilters()
            .Where(t => sellerIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name);

        var productIds = products.Select(p => p.Id).ToList();
        var stock = await _db.InventoryItems.IgnoreQueryFilters()
            .Where(i => productIds.Contains(i.ProductId) && i.Location == "MAIN")
            .GroupBy(i => i.ProductId)
            .Select(g => new { ProductId = g.Key, Available = g.Sum(x => x.OnHand - x.Reserved) })
            .ToDictionaryAsync(x => x.ProductId, x => x.Available);

        return Ok(products.Select(p => new CatalogItemDto(
            p.Id, p.TenantId,
            sellers.GetValueOrDefault(p.TenantId, "Unknown"),
            p.Sku, p.Name, p.UnitPrice.Amount, p.UnitPrice.Currency,
            stock.GetValueOrDefault(p.Id, 0))));
    }
}
