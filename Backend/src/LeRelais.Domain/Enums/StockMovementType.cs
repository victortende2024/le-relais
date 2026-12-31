using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LeRelais.Domain.Enums;

public enum StockMovementType
{
    Reserve = 1,
    Release = 2,
    Commit = 3,
    Adjustment = 4,
    Return = 5,
    Receipt = 6
}
