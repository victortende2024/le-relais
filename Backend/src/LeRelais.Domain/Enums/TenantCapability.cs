using System;
using System.Collections.Generic;
using System.Text;

namespace LeRelais.Domain.Enums;

[Flags]
public enum TenantCapability
{
    None = 0,
    Seller = 1,
    Buyer = 2,
    Carrier = 4
}
