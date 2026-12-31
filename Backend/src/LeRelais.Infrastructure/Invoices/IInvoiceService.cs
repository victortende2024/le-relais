using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Entities;

namespace LeRelais.Infrastructure.Invoices;

public interface IInvoiceService
{
    Task<Invoice> PrepareInvoiceAsync(Order order, CancellationToken ct = default);
    Task<Invoice?> GetAsync(Guid invoiceId, CancellationToken ct = default);
}
