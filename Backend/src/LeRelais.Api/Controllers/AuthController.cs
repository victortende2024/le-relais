using LeRelais.Api.Contracts;
using LeRelais.Domain.Entities;
using LeRelais.Domain.Enums;
using LeRelais.Infrastructure.Auth;
using LeRelais.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _passwords;
    private readonly IJwtTokenService _jwt;

    public AuthController(AppDbContext db, IPasswordHasher passwords, IJwtTokenService jwt)
    {
        _db = db;
        _passwords = passwords;
        _jwt = jwt;
    }

    [HttpPost("register")]
    public async Task<ActionResult<RegisterResponse>> Register(RegisterRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { error = "Email already registered." });

        if (await _db.Tenants.AnyAsync(t => t.Slug == req.CompanySlug))
            return Conflict(new { error = "Company slug already taken." });

        var tenant = new Tenant
        {
            Name = req.CompanyName,
            Slug = req.CompanySlug.ToLowerInvariant(),
            Capabilities = req.Capabilities,
            CountryCode = req.CountryCode,
            BaseCurrency = req.BaseCurrency,
        };

        var user = new User
        {
            Email = email,
            PasswordHash = _passwords.Hash(req.Password),
            FullName = req.FullName,
            Phone = req.Phone,
        };

        var membership = new Membership
        {
            TenantId = tenant.Id,
            UserId = user.Id,
            Role = TenantRole.Owner,
        };

        _db.Tenants.Add(tenant);
        _db.Users.Add(user);
        _db.Memberships.Add(membership);
        await _db.SaveChangesAsync();

        return Ok(new RegisterResponse(tenant.Id, user.Id, "Registered. Please log in."));
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !_passwords.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { error = "Invalid credentials." });

        // For Day 1: pick the user's first active membership as active tenant.
        // Later we'll add a tenant-selection endpoint for multi-membership users.
        var membership = await _db.Memberships
    .IgnoreQueryFilters()
    .Where(m => m.UserId == user.Id && m.IsActive)
    .OrderBy(m => m.CreatedAt)
    .FirstOrDefaultAsync();
        if (membership is null)
            return Forbid();

        var tenant = await _db.Tenants.FirstAsync(t => t.Id == membership.TenantId);

        var (access, accessExp) = _jwt.CreateAccessToken(
            user.Id, tenant.Id, membership.Role.ToString(), ((int)tenant.Capabilities).ToString());
        var (refreshRaw, refreshHash, refreshExp) = _jwt.CreateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TenantId = tenant.Id,
            TokenHash = refreshHash,
            ExpiresAt = refreshExp,
        });
        await _db.SaveChangesAsync();

        return Ok(new LoginResponse(access, accessExp, refreshRaw, tenant.Id, membership.Role.ToString()));
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<LoginResponse>> Refresh(RefreshRequest req)
    {
        var hash = _jwt.HashRefreshToken(req.RefreshToken);
        var existing = await _db.RefreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == hash);
        if (existing is null || existing.RevokedAt is not null || existing.ExpiresAt <= DateTimeOffset.UtcNow)
            return Unauthorized(new { error = "Invalid or expired refresh token." });

        // Auth-time lookup: no tenant claim exists yet, so the global tenant filter must be bypassed.
        var membership = await _db.Memberships
            .IgnoreQueryFilters()
            .FirstAsync(m => m.UserId == existing.UserId && m.TenantId == existing.TenantId);

        var tenant = await _db.Tenants.FirstAsync(t => t.Id == existing.TenantId);

        var (access, accessExp) = _jwt.CreateAccessToken(
            existing.UserId, existing.TenantId,
            membership.Role.ToString(), ((int)tenant.Capabilities).ToString());
        var (refreshRaw, refreshHash, refreshExp) = _jwt.CreateRefreshToken();

        existing.RevokedAt = DateTimeOffset.UtcNow;
        existing.ReplacedByHash = refreshHash;
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = existing.UserId,
            TenantId = existing.TenantId,
            TokenHash = refreshHash,
            ExpiresAt = refreshExp,
        });
        await _db.SaveChangesAsync();

        return Ok(new LoginResponse(access, accessExp, refreshRaw, existing.TenantId, membership.Role.ToString()));
    }
}
