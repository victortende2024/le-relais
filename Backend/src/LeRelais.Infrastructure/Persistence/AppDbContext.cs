using System;
using System.Collections.Generic;
using System.Text;
using LeRelais.Domain.Entities;
using LeRelais.Infrastructure.MultiTenancy;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    private readonly ITenantProvider _tenantProvider;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantProvider tenantProvider)
        : base(options) => _tenantProvider = tenantProvider;

    public Guid? CurrentTenantId => _tenantProvider.TenantId;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<StockLedgerEntry> StockLedgerEntries => Set<StockLedgerEntry>();
    public DbSet<StockReservation> StockReservations => Set<StockReservation>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<TenantInvoiceCounter> TenantInvoiceCounters => Set<TenantInvoiceCounter>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<CarrierRelationship> CarrierRelationships => Set<CarrierRelationship>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentStatusHistory> ShipmentStatusHistory => Set<ShipmentStatusHistory>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Tenant>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(80).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.CountryCode).HasMaxLength(2).IsRequired();
            e.Property(x => x.BaseCurrency).HasMaxLength(3).IsRequired();
        });

        b.Entity<User>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Email).HasMaxLength(256).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.PasswordHash).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        });

        b.Entity<Membership>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
            e.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
        });

        b.Entity<RefreshToken>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Product>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Sku).HasMaxLength(64).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.UnitOfMeasure).HasMaxLength(16).IsRequired();
            e.OwnsOne(x => x.UnitPrice, m =>
            {
                m.Property(p => p.Amount).HasColumnName("UnitPrice").HasPrecision(18, 2);
                m.Property(p => p.Currency).HasColumnName("Currency").HasMaxLength(3);
            });
            e.HasIndex(x => new { x.TenantId, x.Sku }).IsUnique();
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
        });

        b.Entity<InventoryItem>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Location).HasMaxLength(64).IsRequired();
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => new { x.TenantId, x.ProductId, x.Location }).IsUnique();
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
            e.Ignore(x => x.AvailableToPromise);
        });

        b.Entity<StockLedgerEntry>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Reference).HasMaxLength(128);
            e.Property(x => x.Reason).HasMaxLength(500);
            e.HasIndex(x => new { x.TenantId, x.InventoryItemId, x.CreatedAt });
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
        });

        b.Entity<StockReservation>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Status, x.ExpiresAt });
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
        });

        b.Entity<Order>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.OrderNumber).HasMaxLength(64).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.OrderNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Status });
            e.HasIndex(x => new { x.BuyerTenantId, x.Status });
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            e.Property(x => x.PurchaseOrderNumber).HasMaxLength(64);
            e.Property(x => x.Notes).HasMaxLength(2000);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.OrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
        });

        b.Entity<OrderLine>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ProductSku).HasMaxLength(64).IsRequired();
            e.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.LineTotal).HasPrecision(18, 2);
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            e.HasIndex(x => x.OrderId);
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
        });

        b.Entity<OrderStatusHistory>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ChangedByRole).HasMaxLength(32).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500);
            e.HasIndex(x => new { x.OrderId, x.ChangedAt });
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
        });

        b.Entity<Invoice>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.InvoiceNumber).HasMaxLength(32).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.InvoiceNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Status });
            e.HasIndex(x => new { x.BuyerTenantId, x.Status });
            e.HasIndex(x => x.OrderId).IsUnique();
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            e.Property(x => x.BaseCurrency).HasMaxLength(3).IsRequired();
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.TaxAmount).HasPrecision(18, 2);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.Property(x => x.ExchangeRateToBase).HasPrecision(18, 6);
            e.Property(x => x.TotalInBaseCurrency).HasPrecision(18, 2);
            e.Property(x => x.SellerName).HasMaxLength(200).IsRequired();
            e.Property(x => x.BuyerName).HasMaxLength(200).IsRequired();
            e.Property(x => x.SellerTaxId).HasMaxLength(64);
            e.Property(x => x.BuyerTaxId).HasMaxLength(64);
            e.Property(x => x.SellerAddress).HasMaxLength(500);
            e.Property(x => x.BuyerAddress).HasMaxLength(500);
            e.Property(x => x.PurchaseOrderNumber).HasMaxLength(64);
            e.Property(x => x.Notes).HasMaxLength(2000);
            e.Property(x => x.FiscalDeviceSerial).HasMaxLength(64);
            e.Property(x => x.ReceiptGlobalNo).HasMaxLength(64);
            e.Property(x => x.QrCodeUrl).HasMaxLength(500);
            e.Property(x => x.FiscalError).HasMaxLength(500);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
        });

        b.Entity<InvoiceLine>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ProductSku).HasMaxLength(64).IsRequired();
            e.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
            e.Property(x => x.UnitOfMeasure).HasMaxLength(16).IsRequired();
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.LineTotal).HasPrecision(18, 2);
            e.Property(x => x.TaxRate).HasPrecision(5, 4);
            e.Property(x => x.TaxAmount).HasPrecision(18, 2);
            e.HasIndex(x => x.InvoiceId);
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
        });

        b.Entity<TenantInvoiceCounter>(e =>
        {
            e.HasKey(x => new { x.TenantId, x.Year });
        });

        b.Entity<Payment>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Reference).HasMaxLength(64).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.Reference }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.InvoiceId });
            e.HasIndex(x => new { x.BuyerTenantId, x.Status });
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.GatewayReference).HasMaxLength(128);
            e.Property(x => x.GatewayRedirectUrl).HasMaxLength(500);
            e.Property(x => x.GatewayInstructions).HasMaxLength(1000);
            e.Property(x => x.FailureReason).HasMaxLength(500);
            e.Property(x => x.GatewayResponse).HasMaxLength(4000);
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
        });

        b.Entity<CarrierRelationship>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantId, x.CarrierTenantId }).IsUnique();
            e.HasIndex(x => new { x.CarrierTenantId, x.Status });
            e.Property(x => x.Notes).HasMaxLength(500);
            // NOT tenant-filtered — carriers must see relationships across sellers
        });

        b.Entity<Shipment>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ShipmentNumber).HasMaxLength(40).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.ShipmentNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Status });
            e.HasIndex(x => new { x.CarrierTenantId, x.Status });
            e.HasIndex(x => x.OrderId);
            e.Property(x => x.PickupContactName).HasMaxLength(200).IsRequired();
            e.Property(x => x.PickupContactPhone).HasMaxLength(40).IsRequired();
            e.Property(x => x.PickupAddress).HasMaxLength(500).IsRequired();
            e.Property(x => x.DeliveryContactName).HasMaxLength(200).IsRequired();
            e.Property(x => x.DeliveryContactPhone).HasMaxLength(40).IsRequired();
            e.Property(x => x.DeliveryAddress).HasMaxLength(500).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.ProofOfDeliveryName).HasMaxLength(200);
            e.Property(x => x.ProofOfDeliveryNote).HasMaxLength(1000);
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
        });

        b.Entity<ShipmentStatusHistory>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ChangedByRole).HasMaxLength(32).IsRequired();
            e.Property(x => x.ActorParty).HasMaxLength(16).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500);
            e.HasIndex(x => new { x.ShipmentId, x.ChangedAt });
            e.HasQueryFilter(x => x.TenantId == CurrentTenantId);
        });
    }
}
