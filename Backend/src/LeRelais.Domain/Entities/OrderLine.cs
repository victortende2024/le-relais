using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LeRelais.Domain.Entities;

public class OrderLine : ITenantEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid OrderId { get; set; }

    public Guid ProductId { get; set; }
    public string ProductSku { get; set; } = default!;
    public string ProductName { get; set; } = default!;

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal LineTotal { get; set; }

    // Populated when the order is placed — used later for commit/release on payment.
    public Guid? ReservationId { get; set; }
}
