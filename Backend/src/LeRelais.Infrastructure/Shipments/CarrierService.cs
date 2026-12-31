using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Entities;
using LeRelais.Domain.Enums;
using LeRelais.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Infrastructure.Shipments;

public class CarrierService : ICarrierService
{
    private readonly AppDbContext _db;

    public CarrierService(AppDbContext db) => _db = db;

    public async Task<CarrierResult> AddRelationshipAsync(AddCarrierCommand cmd, CancellationToken ct = default)
    {
        var email = cmd.CarrierEmail.Trim().ToLowerInvariant();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
            return CarrierResult.Fail("No account found for that email. The carrier must register first.");

        var membership = await _db.Memberships
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.UserId == user.Id && m.IsActive, ct);
        if (membership is null)
            return CarrierResult.Fail("That user has no active tenant.");

        var carrierTenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == membership.TenantId, ct);
        if (carrierTenant is null)
            return CarrierResult.Fail("Carrier tenant not found.");

        if ((carrierTenant.Capabilities & TenantCapability.Carrier) != TenantCapability.Carrier)
            return CarrierResult.Fail("That business is not registered as a carrier.");

        if (carrierTenant.Id == cmd.SellerTenantId)
            return CarrierResult.Fail("You cannot add yourself as a carrier.");

        var existing = await _db.CarrierRelationships
            .FirstOrDefaultAsync(r => r.TenantId == cmd.SellerTenantId
                                   && r.CarrierTenantId == carrierTenant.Id, ct);
        if (existing is not null)
            return CarrierResult.Ok(existing.Id);

        var rel = new CarrierRelationship
        {
            TenantId = cmd.SellerTenantId,
            CarrierTenantId = carrierTenant.Id,
            Status = CarrierRelationshipStatus.Active,
            Notes = cmd.Notes,
        };
        _db.CarrierRelationships.Add(rel);
        await _db.SaveChangesAsync(ct);
        return CarrierResult.Ok(rel.Id);
    }

    public async Task<CarrierResult> RemoveRelationshipAsync(Guid relationshipId, Guid sellerTenantId, CancellationToken ct = default)
    {
        var rel = await _db.CarrierRelationships
            .FirstOrDefaultAsync(r => r.Id == relationshipId && r.TenantId == sellerTenantId, ct);
        if (rel is null) return CarrierResult.Fail("Relationship not found.");

        _db.CarrierRelationships.Remove(rel);
        await _db.SaveChangesAsync(ct);
        return CarrierResult.Ok(relationshipId);
    }
}
