using LeRelais.Domain.Entities;
using LeRelais.Domain.Enums;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Infrastructure.Invoices;

public class InvoiceService : IInvoiceService
{
    private readonly AppDbContext _db;
    private readonly ITenantProvider _tenant;

    public InvoiceService(AppDbContext db, ITenantProvider tenant)
    {
        _db = db; _tenant = tenant;
    }

    /// <summary>
    /// Builds the invoice (with lines) and adds it to the current DbContext.
    /// Does NOT call SaveChanges — the caller (OrderService.ConfirmAsync)
    /// persists the whole thing atomically.
    /// </summary>
    public async Task<Invoice> PrepareInvoiceAsync(Order order, CancellationToken ct = default)
    {
        var year = DateTime.UtcNow.Year;

        // Allocate the next invoice number for this seller in this year.
        var counter = await _db.TenantInvoiceCounters
            .FirstOrDefaultAsync(c => c.TenantId == order.TenantId && c.Year == year, ct);
        if (counter is null)
        {
            counter = new TenantInvoiceCounter { TenantId = order.TenantId, Year = year, LastNumber = 0 };
            _db.TenantInvoiceCounters.Add(counter);
        }
        counter.LastNumber++;

        var invoiceNumber = $"INV-{year}-{counter.LastNumber:D5}";

        // Snapshot party info — invoices are immutable.
        var seller = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == order.TenantId, ct);
        var buyer = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == order.BuyerTenantId, ct);

        var invoice = new Invoice
        {
            TenantId = order.TenantId,
            BuyerTenantId = order.BuyerTenantId,
            OrderId = order.Id,
            InvoiceNumber = invoiceNumber,
            Status = InvoiceStatus.Issued,
            IssueDate = DateTimeOffset.UtcNow,
            SellerName = seller?.Name ?? "Unknown seller",
            BuyerName = buyer?.Name ?? "Unknown buyer",
            Currency = order.Currency,
            Subtotal = order.Subtotal,
            TaxAmount = 0m,          // VAT wiring is Phase 2
            Total = order.Total,
            BaseCurrency = seller?.BaseCurrency ?? "USD",
            PurchaseOrderNumber = order.PurchaseOrderNumber,
            Notes = order.Notes,
            FiscalStatus = FiscalStatus.NotSubmitted,
        };

        foreach (var ol in order.Lines)
        {
            invoice.Lines.Add(new InvoiceLine
            {
                TenantId = order.TenantId,
                ProductSku = ol.ProductSku,
                ProductName = ol.ProductName,
                UnitOfMeasure = "EA",
                Quantity = ol.Quantity,
                UnitPrice = ol.UnitPrice,
                LineTotal = ol.LineTotal,
                TaxRate = 0m,
                TaxAmount = 0m,
            });
        }

        _db.Invoices.Add(invoice);
        return invoice;
    }

    public async Task<Invoice?> GetAsync(Guid invoiceId, CancellationToken ct = default)
    {
        var currentTenant = _tenant.TenantId!.Value;
        return await _db.Invoices
            .IgnoreQueryFilters()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == invoiceId
                && (i.TenantId == currentTenant || i.BuyerTenantId == currentTenant), ct);
    }
}
