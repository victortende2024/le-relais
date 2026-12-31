using System;
using System.Collections.Generic;
using System.Text;

namespace LeRelais.Domain.Entities;

public interface ITenantEntity
{
    Guid TenantId { get; set; }
}
