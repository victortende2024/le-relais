using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LeRelais.Domain.Enums;

public enum OrderStatus
{
    Draft = 1,
    Placed = 2,
    Confirmed = 3,
    PartiallyFulfilled = 4,
    Fulfilled = 5,
    Cancelled = 6
}
