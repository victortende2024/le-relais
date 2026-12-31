using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace LeRelais.Infrastructure.MultiTenancy;

public class HttpContextTenantProvider : ITenantProvider
{
    private readonly IHttpContextAccessor _accessor;
    public HttpContextTenantProvider(IHttpContextAccessor accessor) => _accessor = accessor;

    public Guid? TenantId => ReadGuid("tenant_id");
    public Guid? UserId => ReadGuid(ClaimTypes.NameIdentifier) ?? ReadGuid("sub");

    private Guid? ReadGuid(string claimType)
    {
        var value = _accessor.HttpContext?.User?.FindFirst(claimType)?.Value;
        return Guid.TryParse(value, out var g) ? g : null;
    }
}
