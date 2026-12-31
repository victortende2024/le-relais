using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace LeRelais.Domain.Enums;

public enum ShipmentStatus
{
    Pending = 1,          // created, awaiting carrier acceptance
    CarrierAssigned = 2,  // carrier accepted
    PickedUp = 3,
    InTransit = 4,
    OutForDelivery = 5,
    Delivered = 6,
    Failed = 7,
    Cancelled = 8
}
