using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Enums;

namespace LeRelais.Domain.Entities;

public class Invoice : ITenantEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Seller's tenant
    public Guid TenantId { get; set; }
    public Guid BuyerTenantId { get; set; }
    public Guid OrderId { get; set; }

    public string InvoiceNumber { get; set; } = default!;
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Issued;

    public DateTimeOffset IssueDate { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DueDate { get; set; }

    // Immutable snapshot of the parties at issue time
    public string SellerName { get; set; } = default!;
    public string? SellerAddress { get; set; }
    public string? SellerTaxId { get; set; }
    public string BuyerName { get; set; } = default!;
    public string? BuyerAddress { get; set; }
    public string? BuyerTaxId { get; set; }

    public string Currency { get; set; } = "USD";
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }

    // Currency snapshot (for future ZiG / multi-currency)
    public string BaseCurrency { get; set; } = "USD";
    public decimal? ExchangeRateToBase { get; set; }
    public decimal? TotalInBaseCurrency { get; set; }

    public string? PurchaseOrderNumber { get; set; }
    public string? Notes { get; set; }

    // ZIMRA FDMS — populated when live submission is wired up
    public FiscalStatus FiscalStatus { get; set; } = FiscalStatus.NotSubmitted;
    public string? FiscalDeviceSerial { get; set; }
    public string? ReceiptGlobalNo { get; set; }
    public int? FiscalDayNo { get; set; }
    public string? QrCodeUrl { get; set; }
    public DateTimeOffset? FiscalSubmittedAt { get; set; }
    public string? FiscalError { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset? VoidedAt { get; set; }

    public ICollection<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
}
