using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Enums;

namespace LeRelais.Domain.Orders;

public static class OrderStateMachine
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Allowed = new()
    {
        [OrderStatus.Draft] = new[] { OrderStatus.Placed, OrderStatus.Cancelled },
        [OrderStatus.Placed] = new[] { OrderStatus.Confirmed, OrderStatus.Cancelled },
        [OrderStatus.Confirmed] = new[] { OrderStatus.PartiallyFulfilled, OrderStatus.Fulfilled, OrderStatus.Cancelled },
        [OrderStatus.PartiallyFulfilled] = new[] { OrderStatus.Fulfilled, OrderStatus.Cancelled },
        [OrderStatus.Fulfilled] = Array.Empty<OrderStatus>(),
        [OrderStatus.Cancelled] = Array.Empty<OrderStatus>()
    };

    public static bool CanTransition(OrderStatus from, OrderStatus to) =>
        Allowed.TryGetValue(from, out var allowed) && allowed.Contains(to);

    public static OrderStatus[] AllowedNext(OrderStatus from) =>
        Allowed.TryGetValue(from, out var allowed) ? allowed : Array.Empty<OrderStatus>();
}
