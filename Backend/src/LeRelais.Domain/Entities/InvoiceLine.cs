using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LeRelais.Domain.Entities;

public class InvoiceLine : ITenantEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid InvoiceId { get; set; }

    public string ProductSku { get; set; } = default!;
    public string ProductName { get; set; } = default!;
    public string UnitOfMeasure { get; set; } = "EA";

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }

    public decimal TaxRate { get; set; }
    public decimal TaxAmount { get; set; }
}
