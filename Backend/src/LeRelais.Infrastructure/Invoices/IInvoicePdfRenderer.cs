using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Entities;

namespace LeRelais.Infrastructure.Invoices;

public interface IInvoicePdfRenderer
{
    byte[] Render(Invoice invoice);
}
