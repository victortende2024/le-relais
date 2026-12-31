using System;
using System.Collections.Generic;
using System.Text;

namespace LeRelais.Infrastructure.MultiTenancy;

public interface ITenantProvider
{
    Guid? TenantId { get; }
    Guid? UserId { get; }
}
