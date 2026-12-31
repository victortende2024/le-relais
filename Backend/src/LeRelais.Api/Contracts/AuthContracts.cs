using LeRelais.Domain.Enums;

namespace LeRelais.Api.Contracts;

public record RegisterRequest(
    string Email,
    string Password,
    string FullName,
    string? Phone,
    string CompanyName,
    string CompanySlug,
    TenantCapability Capabilities,
    string CountryCode = "ZW",
    string BaseCurrency = "USD");

public record RegisterResponse(Guid TenantId, Guid UserId, string Message);

public record LoginRequest(string Email, string Password);

public record LoginResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    Guid TenantId,
    string Role);

public record RefreshRequest(string RefreshToken);

public record MeResponse(
    Guid UserId,
    string Email,
    string FullName,
    Guid TenantId,
    string TenantName,
    string Role,
    TenantCapability Capabilities,
    string CountryCode,
    string BaseCurrency);
