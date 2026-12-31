using LeRelais.Domain.Entities;
using LeRelais.Domain.Enums;
using LeRelais.Domain.ValueObjects;
using LeRelais.Infrastructure.Auth;
using LeRelais.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Infrastructure.Seeding;

public record SeedResult(bool Seeded, string? Message);

public interface IDemoSeedService
{
    Task<SeedResult> SeedIfEmptyAsync(CancellationToken ct = default);
}

public class DemoSeedService : IDemoSeedService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _passwords;

    public DemoSeedService(AppDbContext db, IPasswordHasher passwords)
    {
        _db = db;
        _passwords = passwords;
    }

    public async Task<SeedResult> SeedIfEmptyAsync(CancellationToken ct = default)
    {
        if (await _db.Tenants.AnyAsync(t => t.Slug == "demo-seller", ct))
            return new SeedResult(false, "Demo data already exists.");

        var sellerTenantId = Guid.NewGuid();
        var buyerTenantId = Guid.NewGuid();
        var carrierTenantId = Guid.NewGuid();

        var sellerOwner = new User
        {
            Email = "seller@demo.lerelais.zw",
            PasswordHash = _passwords.Hash("Password123"),
            FullName = "Tendai Moyo",
            Phone = "+263771000001",
        };
        var buyerOwner = new User
        {
            Email = "buyer@demo.lerelais.zw",
            PasswordHash = _passwords.Hash("Password123"),
            FullName = "Rudo Ncube",
            Phone = "+263771000002",
        };
        var carrierOwner = new User
        {
            Email = "courier@demo.lerelais.zw",
            PasswordHash = _passwords.Hash("Password123"),
            FullName = "Kudzai Dube",
            Phone = "+263771000003",
        };

        _db.Users.AddRange(sellerOwner, buyerOwner, carrierOwner);

        _db.Tenants.AddRange(
            new Tenant
            {
                Id = sellerTenantId,
                Name = "Acme Wholesale",
                Slug = "demo-seller",
                Capabilities = TenantCapability.Seller | TenantCapability.Buyer,
                CountryCode = "ZW",
                BaseCurrency = "USD",
            },
            new Tenant
            {
                Id = buyerTenantId,
                Name = "Beta Retail",
                Slug = "demo-buyer",
                Capabilities = TenantCapability.Buyer,
                CountryCode = "ZW",
                BaseCurrency = "USD",
            },
            new Tenant
            {
                Id = carrierTenantId,
                Name = "Swift Courier",
                Slug = "demo-carrier",
                Capabilities = TenantCapability.Carrier,
                CountryCode = "ZW",
                BaseCurrency = "USD",
            });

        _db.Memberships.AddRange(
            new Membership { TenantId = sellerTenantId, UserId = sellerOwner.Id, Role = TenantRole.Owner },
            new Membership { TenantId = buyerTenantId, UserId = buyerOwner.Id, Role = TenantRole.Owner },
            new Membership { TenantId = carrierTenantId, UserId = carrierOwner.Id, Role = TenantRole.Owner });

        var p1 = new Product
        {
            TenantId = sellerTenantId,
            Sku = "WIDGET-001",
            Name = "Steel Widgets (10-pack)",
            Description = "Industrial steel widgets, sold in packs of 10.",
            UnitPrice = new Money(12.50m, "USD"),
            UnitOfMeasure = "PK",
        };
        var p2 = new Product
        {
            TenantId = sellerTenantId,
            Sku = "WIDGET-002",
            Name = "Premium Widgets (10-pack)",
            Description = "Precision-machined premium widgets, pack of 10.",
            UnitPrice = new Money(25.00m, "USD"),
            UnitOfMeasure = "PK",
        };
        var p3 = new Product
        {
            TenantId = sellerTenantId,
            Sku = "GASKET-001",
            Name = "Bulk Gaskets (100-pack)",
            Description = "High-temperature gaskets, bulk 100-pack.",
            UnitPrice = new Money(8.75m, "USD"),
            UnitOfMeasure = "PK",
        };
        _db.Products.AddRange(p1, p2, p3);

        var stock1 = new InventoryItem { TenantId = sellerTenantId, ProductId = p1.Id, Location = "MAIN", OnHand = 200, Reserved = 0 };
        var stock2 = new InventoryItem { TenantId = sellerTenantId, ProductId = p2.Id, Location = "MAIN", OnHand = 50, Reserved = 10 };
        var stock3 = new InventoryItem { TenantId = sellerTenantId, ProductId = p3.Id, Location = "MAIN", OnHand = 500, Reserved = 0 };
        _db.InventoryItems.AddRange(stock1, stock2, stock3);

        _db.StockLedgerEntries.AddRange(
            new StockLedgerEntry { TenantId = sellerTenantId, InventoryItemId = stock1.Id, ProductId = p1.Id, Type = StockMovementType.Receipt, OnHandDelta = 200, Reference = "Initial seed" },
            new StockLedgerEntry { TenantId = sellerTenantId, InventoryItemId = stock2.Id, ProductId = p2.Id, Type = StockMovementType.Receipt, OnHandDelta = 50, Reference = "Initial seed" },
            new StockLedgerEntry { TenantId = sellerTenantId, InventoryItemId = stock3.Id, ProductId = p3.Id, Type = StockMovementType.Receipt, OnHandDelta = 500, Reference = "Initial seed" });

        _db.CarrierRelationships.Add(new CarrierRelationship
        {
            TenantId = sellerTenantId,
            CarrierTenantId = carrierTenantId,
            Status = CarrierRelationshipStatus.Active,
            Notes = "Preferred carrier",
        });

        var order1 = new Order
        {
            TenantId = sellerTenantId,
            BuyerTenantId = buyerTenantId,
            OrderNumber = "ORD-DEMO-DRAFT-001",
            Status = OrderStatus.Draft,
            Currency = "USD",
            PurchaseOrderNumber = "PO-2026-001",
            Notes = "Draft order ready to place during demo.",
        };
        order1.Lines.Add(new OrderLine
        {
            TenantId = sellerTenantId,
            ProductId = p1.Id,
            ProductSku = p1.Sku,
            ProductName = p1.Name,
            Quantity = 5,
            UnitPrice = 12.50m,
            Currency = "USD",
            LineTotal = 62.50m,
        });
        order1.Subtotal = 62.50m;
        order1.Total = 62.50m;
        _db.Orders.Add(order1);

        var order2 = new Order
        {
            TenantId = sellerTenantId,
            BuyerTenantId = buyerTenantId,
            OrderNumber = "ORD-DEMO-PLACED-002",
            Status = OrderStatus.Placed,
            Currency = "USD",
            PurchaseOrderNumber = "PO-2026-002",
            Notes = "Placed order ready for seller to confirm.",
            PlacedAt = DateTimeOffset.UtcNow,
        };
        var line2 = new OrderLine
        {
            TenantId = sellerTenantId,
            ProductId = p2.Id,
            ProductSku = p2.Sku,
            ProductName = p2.Name,
            Quantity = 10,
            UnitPrice = 25.00m,
            Currency = "USD",
            LineTotal = 250.00m,
        };
        order2.Lines.Add(line2);
        order2.Subtotal = 250.00m;
        order2.Total = 250.00m;
        _db.Orders.Add(order2);

        var reservation = new StockReservation
        {
            TenantId = sellerTenantId,
            InventoryItemId = stock2.Id,
            ProductId = p2.Id,
            Quantity = 10,
            OrderId = order2.Id,
            Status = ReservationStatus.Active,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
            IdempotencyKey = $"seed-order-{order2.Id}",
        };
        _db.StockReservations.Add(reservation);
        line2.ReservationId = reservation.Id;

        _db.StockLedgerEntries.Add(new StockLedgerEntry
        {
            TenantId = sellerTenantId,
            InventoryItemId = stock2.Id,
            ProductId = p2.Id,
            Type = StockMovementType.Reserve,
            OnHandDelta = 0,
            ReservedDelta = 10,
            Reference = order2.Id.ToString(),
        });

        _db.OrderStatusHistory.Add(new OrderStatusHistory
        {
            TenantId = sellerTenantId,
            OrderId = order2.Id,
            FromStatus = OrderStatus.Draft,
            ToStatus = OrderStatus.Placed,
            ChangedByUserId = buyerOwner.Id,
            ChangedByRole = "Owner",
            Reason = "Seed: buyer placed order.",
        });

        await _db.SaveChangesAsync(ct);
        return new SeedResult(true, "Demo data seeded.");
    }
}
