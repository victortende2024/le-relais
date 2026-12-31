using LeRelais.Api.Contracts;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Persistence;
using LeRelais.Infrastructure.Shipments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/carriers")]
public class CarriersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICarrierService _carriers;
    private readonly ITenantProvider _tenant;

    public CarriersController(AppDbContext db, ICarrierService carriers, ITenantProvider tenant)
    {
        _db = db; _carriers = carriers; _tenant = tenant;
    }

    [HttpGet]
    public async Task<ActionResult<List<CarrierSummaryDto>>> List()
    {
        var rows = await _db.CarrierRelationships
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var ids = rows.Select(r => r.CarrierTenantId).Distinct().ToList();
        var names = await _db.Tenants.Where(t => ids.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name);

        return Ok(rows.Select(r => new CarrierSummaryDto(
            r.Id, r.CarrierTenantId,
            names.GetValueOrDefault(r.CarrierTenantId, "Unknown carrier"),
            r.Status.ToString(), r.CreatedAt)).ToList());
    }

    [HttpPost]
    public async Task<ActionResult> Add(AddCarrierRequest req)
    {
        var sellerTenantId = _tenant.TenantId!.Value;
        var result = await _carriers.AddRelationshipAsync(
            new AddCarrierCommand(sellerTenantId, req.CarrierEmail, req.Notes));
        return result.Success
            ? Ok(new { relationshipId = result.RelationshipId })
            : BadRequest(new { error = result.Error });
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Remove(Guid id)
    {
        var sellerTenantId = _tenant.TenantId!.Value;
        var result = await _carriers.RemoveRelationshipAsync(id, sellerTenantId);
        return result.Success ? Ok() : BadRequest(new { error = result.Error });
    }
}