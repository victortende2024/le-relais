using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Enums;

namespace LeRelais.Domain.Shipments;

public static class ShipmentStateMachine
{
    private static readonly Dictionary<ShipmentStatus, ShipmentStatus[]> Allowed = new()
    {
        [ShipmentStatus.Pending] = new[] { ShipmentStatus.CarrierAssigned, ShipmentStatus.Cancelled },
        [ShipmentStatus.CarrierAssigned] = new[] { ShipmentStatus.PickedUp, ShipmentStatus.Cancelled },
        [ShipmentStatus.PickedUp] = new[] { ShipmentStatus.InTransit, ShipmentStatus.Delivered, ShipmentStatus.Failed },
        [ShipmentStatus.InTransit] = new[] { ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered, ShipmentStatus.Failed },
        [ShipmentStatus.OutForDelivery] = new[] { ShipmentStatus.Delivered, ShipmentStatus.Failed },
        [ShipmentStatus.Delivered] = Array.Empty<ShipmentStatus>(),
        [ShipmentStatus.Failed] = Array.Empty<ShipmentStatus>(),
        [ShipmentStatus.Cancelled] = Array.Empty<ShipmentStatus>()
    };

    public static bool CanTransition(ShipmentStatus from, ShipmentStatus to) =>
        Allowed.TryGetValue(from, out var a) && a.Contains(to);
}
