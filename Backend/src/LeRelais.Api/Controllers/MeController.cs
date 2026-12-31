using LeRelais.Api.Contracts;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/me")]
public class MeController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantProvider _tenant;
    private readonly IHttpContextAccessor _accessor;

    public MeController(AppDbContext db, ITenantProvider tenant, IHttpContextAccessor accessor)
    {
        _db = db; _tenant = tenant; _accessor = accessor;
    }

    [HttpGet]
    public async Task<ActionResult<MeResponse>> Get()
    {
        var userId = _tenant.UserId
            ?? throw new UnauthorizedAccessException("Missing user id claim.");
        var tenantId = _tenant.TenantId
            ?? throw new UnauthorizedAccessException("Missing tenant_id claim.");

        // Membership has a global query filter scoped to the current tenant,
        // so this lookup is implicitly tenant-scoped.
        var membership = await _db.Memberships
            .FirstOrDefaultAsync(m => m.UserId == userId && m.TenantId == tenantId)
            ?? throw new UnauthorizedAccessException("No active membership for this tenant.");

        var user = await _db.Users.FirstAsync(u => u.Id == userId);
        var tenant = await _db.Tenants.FirstAsync(t => t.Id == tenantId);

        return Ok(new MeResponse(
            user.Id, user.Email, user.FullName,
            tenant.Id, tenant.Name, membership.Role.ToString(),
            tenant.Capabilities, tenant.CountryCode, tenant.BaseCurrency));
    }
}
