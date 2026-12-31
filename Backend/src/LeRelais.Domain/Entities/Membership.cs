using System;
using System.Collections.Generic;
using System.Text;
using LeRelais.Domain.Enums;

namespace LeRelais.Domain.Entities;

public class Membership : ITenantEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public TenantRole Role { get; set; } = TenantRole.Member;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
