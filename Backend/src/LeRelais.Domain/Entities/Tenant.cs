using System;
using System.Collections.Generic;
using System.Text;
using LeRelais.Domain.Enums;

namespace LeRelais.Domain.Entities;

public class Tenant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = default!;
    public string Slug { get; set; } = default!;
    public TenantCapability Capabilities { get; set; } = TenantCapability.Buyer;
    public string CountryCode { get; set; } = "ZW";
    public string BaseCurrency { get; set; } = "USD";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
