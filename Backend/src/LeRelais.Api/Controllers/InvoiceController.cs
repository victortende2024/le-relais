using LeRelais.Api.Contracts;
using LeRelais.Domain.Entities;
using LeRelais.Infrastructure.Invoices;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/invoices")]
public class InvoicesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantProvider _tenant;
    private readonly IInvoicePdfRenderer _pdf;

    public InvoicesController(AppDbContext db, ITenantProvider tenant, IInvoicePdfRenderer pdf)
    {
        _db = db; _tenant = tenant; _pdf = pdf;
    }

    [HttpGet("issued")]
    public async Task<ActionResult<List<InvoiceSummaryDto>>> Issued()
    {
        var invoices = await _db.Invoices
            .OrderByDescending(i => i.IssueDate)
            .ToListAsync();

        var buyerIds = invoices.Select(i => i.BuyerTenantId).Distinct().ToList();
        var buyers = await _db.Tenants.Where(t => buyerIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name);

        return Ok(invoices.Select(i => new InvoiceSummaryDto(
            i.Id, i.InvoiceNumber, i.OrderId, i.Status.ToString(),
            i.Currency, i.Total, i.IssueDate,
            buyers.GetValueOrDefault(i.BuyerTenantId, "Unknown buyer"),
            i.FiscalStatus.ToString())).ToList());
    }

    [HttpGet("received")]
    public async Task<ActionResult<List<InvoiceSummaryDto>>> Received()
    {
        var buyerTenantId = _tenant.TenantId!.Value;
        var invoices = await _db.Invoices
            .IgnoreQueryFilters()
            .Where(i => i.BuyerTenantId == buyerTenantId)
            .OrderByDescending(i => i.IssueDate)
            .ToListAsync();

        var sellerIds = invoices.Select(i => i.TenantId).Distinct().ToList();
        var sellers = await _db.Tenants.Where(t => sellerIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name);

        return Ok(invoices.Select(i => new InvoiceSummaryDto(
            i.Id, i.InvoiceNumber, i.OrderId, i.Status.ToString(),
            i.Currency, i.Total, i.IssueDate,
            sellers.GetValueOrDefault(i.TenantId, "Unknown seller"),
            i.FiscalStatus.ToString())).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<InvoiceDetailDto>> Get(Guid id)
    {
        var invoice = await _db.Invoices
            .IgnoreQueryFilters()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (invoice is null) return NotFound();

        var currentTenant = _tenant.TenantId!.Value;
        if (invoice.TenantId != currentTenant && invoice.BuyerTenantId != currentTenant)
            return Forbid();

        var orderNumber = await _db.Orders
            .IgnoreQueryFilters()
            .Where(o => o.Id == invoice.OrderId)
            .Select(o => o.OrderNumber)
            .FirstOrDefaultAsync() ?? "—";

        return Ok(ToDetail(invoice, orderNumber));
    }

    [HttpGet("{id}/pdf")]
    public async Task<IActionResult> Pdf(Guid id)
    {
        var invoice = await _db.Invoices
            .IgnoreQueryFilters()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (invoice is null) return NotFound();

        var currentTenant = _tenant.TenantId!.Value;
        if (invoice.TenantId != currentTenant && invoice.BuyerTenantId != currentTenant)
            return Forbid();

        var bytes = _pdf.Render(invoice);
        return File(bytes, "application/pdf", $"{invoice.InvoiceNumber}.pdf");
    }

    private static InvoiceDetailDto ToDetail(Invoice i, string orderNumber) => new(
        i.Id, i.InvoiceNumber, i.OrderId, orderNumber,
        i.TenantId, i.BuyerTenantId,
        i.SellerName, i.SellerAddress, i.SellerTaxId,
        i.BuyerName, i.BuyerAddress, i.BuyerTaxId,
        i.Status.ToString(), i.Currency, i.BaseCurrency,
        i.Subtotal, i.TaxAmount, i.Total,
        i.PurchaseOrderNumber, i.Notes,
        i.IssueDate, i.DueDate,
        i.CreatedAt, i.PaidAt, i.VoidedAt,
        i.FiscalStatus.ToString(),
        i.FiscalDeviceSerial, i.ReceiptGlobalNo, i.FiscalDayNo,
        i.QrCodeUrl, i.FiscalSubmittedAt,
        i.Lines.Select(l => new InvoiceLineDto(
            l.Id, l.ProductSku, l.ProductName, l.UnitOfMeasure,
            l.Quantity, l.UnitPrice, l.LineTotal, l.TaxRate, l.TaxAmount)).ToList());
}
