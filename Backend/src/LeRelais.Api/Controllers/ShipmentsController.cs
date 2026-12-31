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
[Route("api/v1/shipments")]
public class ShipmentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IShipmentService _shipments;
    private readonly ITenantProvider _tenant;

    public ShipmentsController(AppDbContext db, IShipmentService shipments, ITenantProvider tenant)
    {
        _db = db; _shipments = shipments; _tenant = tenant;
    }

    private (Guid userId, string role) Actor() =>
        (_tenant.UserId!.Value, User.FindFirst("role")?.Value ?? "Member");

    [HttpPost]
    public async Task<ActionResult> Create(CreateShipmentRequest req)
    {
        var (uid, role) = Actor();
        var sellerTenantId = _tenant.TenantId!.Value;
        var result = await _shipments.CreateAsync(new CreateShipmentCommand(
            sellerTenantId, req.OrderId, req.CarrierTenantId,
            req.PickupContactName, req.PickupContactPhone, req.PickupAddress,
            req.DeliveryContactName, req.DeliveryContactPhone, req.DeliveryAddress,
            req.Notes), uid, role);

        return result.Success
            ? Ok(new { shipmentId = result.ShipmentId })
            : BadRequest(new { error = result.Error });
    }

    /// Seller's outgoing shipments
    [HttpGet("selling")]
    public async Task<ActionResult<List<ShipmentSummaryDto>>> Selling()
    {
        var rows = await _db.Shipments
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();
        return Ok(await EnrichAsync(rows));
    }

    /// Carrier's incoming shipments (cross-tenant)
    [HttpGet("carrier")]
    public async Task<ActionResult<List<ShipmentSummaryDto>>> Carrier()
    {
        var carrierTenantId = _tenant.TenantId!.Value;
        var rows = await _db.Shipments
            .IgnoreQueryFilters()
            .Where(s => s.CarrierTenantId == carrierTenantId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();
        return Ok(await EnrichAsync(rows));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ShipmentDetailDto>> Get(Guid id)
    {
        var shipment = await _db.Shipments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == id);
        if (shipment is null) return NotFound();

        var currentTenant = _tenant.TenantId!.Value;
        if (shipment.TenantId != currentTenant && shipment.CarrierTenantId != currentTenant)
            return Forbid();

        var orderNumber = await _db.Orders.IgnoreQueryFilters()
            .Where(o => o.Id == shipment.OrderId).Select(o => o.OrderNumber)
            .FirstOrDefaultAsync() ?? "—";
        var sellerName = await _db.Tenants.Where(t => t.Id == shipment.TenantId)
            .Select(t => t.Name).FirstOrDefaultAsync() ?? "Unknown seller";
        var carrierName = await _db.Tenants.Where(t => t.Id == shipment.CarrierTenantId)
            .Select(t => t.Name).FirstOrDefaultAsync() ?? "Unknown carrier";

        return Ok(new ShipmentDetailDto(
            shipment.Id, shipment.ShipmentNumber, shipment.OrderId, orderNumber,
            shipment.TenantId, sellerName,
            shipment.CarrierTenantId, carrierName,
            shipment.Status.ToString(), shipment.Method.ToString(),
            shipment.PickupContactName, shipment.PickupContactPhone, shipment.PickupAddress,
            shipment.DeliveryContactName, shipment.DeliveryContactPhone, shipment.DeliveryAddress,
            shipment.Notes,
            shipment.ProofOfDeliveryName, shipment.ProofOfDeliveryNote,
            shipment.CreatedAt, shipment.CarrierAssignedAt,
            shipment.PickedUpAt, shipment.DeliveredAt,
            shipment.FailedAt, shipment.CancelledAt));
    }

    [HttpGet("{id}/history")]
    public async Task<ActionResult<List<ShipmentHistoryDto>>> History(Guid id)
    {
        var currentTenant = _tenant.TenantId!.Value;
        var shipment = await _db.Shipments.IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == id);
        if (shipment is null) return NotFound();
        if (shipment.TenantId != currentTenant && shipment.CarrierTenantId != currentTenant)
            return Forbid();

        var rows = await _db.ShipmentStatusHistory
            .IgnoreQueryFilters()
            .Where(h => h.ShipmentId == id)
            .OrderBy(h => h.ChangedAt)
            .Select(h => new ShipmentHistoryDto(
                h.Id, h.FromStatus.ToString(), h.ToStatus.ToString(),
                h.ActorParty, h.ChangedByRole, h.Reason, h.ChangedAt))
            .ToListAsync();
        return Ok(rows);
    }

    [HttpPost("{id}/accept")]
    public async Task<ActionResult> Accept(Guid id)
    {
        var (uid, role) = Actor();
        var r = await _shipments.AcceptAsync(id, uid, role);
        return r.Success ? Ok() : BadRequest(new { error = r.Error });
    }

    [HttpPost("{id}/pickup")]
    public async Task<ActionResult> Pickup(Guid id)
    {
        var (uid, role) = Actor();
        var r = await _shipments.PickupAsync(id, uid, role);
        return r.Success ? Ok() : BadRequest(new { error = r.Error });
    }

    [HttpPost("{id}/deliver")]
    public async Task<ActionResult> Deliver(Guid id, DeliverRequest req)
    {
        var (uid, role) = Actor();
        var r = await _shipments.DeliverAsync(id, req.ProofName, req.ProofNote, uid, role);
        return r.Success ? Ok() : BadRequest(new { error = r.Error });
    }

    [HttpPost("{id}/fail")]
    public async Task<ActionResult> Fail(Guid id, ReasonRequest req)
    {
        var (uid, role) = Actor();
        var r = await _shipments.FailAsync(id, req.Reason, uid, role);
        return r.Success ? Ok() : BadRequest(new { error = r.Error });
    }

    [HttpPost("{id}/cancel")]
    public async Task<ActionResult> Cancel(Guid id, ReasonRequest req)
    {
        var (uid, role) = Actor();
        var r = await _shipments.CancelAsync(id, req.Reason, uid, role);
        return r.Success ? Ok() : BadRequest(new { error = r.Error });
    }

    private async Task<List<ShipmentSummaryDto>> EnrichAsync(List<Domain.Entities.Shipment> rows)
    {
        var carrierIds = rows.Select(s => s.CarrierTenantId).Distinct().ToList();
        var names = await _db.Tenants.Where(t => carrierIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name);

        return rows.Select(s => new ShipmentSummaryDto(
            s.Id, s.ShipmentNumber, s.OrderId, s.CarrierTenantId,
            names.GetValueOrDefault(s.CarrierTenantId, "Unknown carrier"),
            s.Status.ToString(), s.Method.ToString(),
            s.DeliveryContactName, s.DeliveryAddress,
            s.CreatedAt, s.DeliveredAt)).ToList();
    }
}