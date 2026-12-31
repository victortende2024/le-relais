using LeRelais.Api.Contracts;
using LeRelais.Domain.Entities;
using LeRelais.Domain.Enums;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeRelais.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantProvider _tenant;

    public DashboardController(AppDbContext db, ITenantProvider tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get()
    {
        var tenantId = _tenant.TenantId!.Value;
        var tenant = await _db.Tenants.FirstAsync(t => t.Id == tenantId);

        SellerDashboardDto? seller = null;
        BuyerDashboardDto? buyer = null;
        CarrierDashboardDto? carrier = null;

        if ((tenant.Capabilities & TenantCapability.Seller) != 0)
            seller = await BuildSellerAsync(tenantId, tenant.BaseCurrency);
        if ((tenant.Capabilities & TenantCapability.Buyer) != 0)
            buyer = await BuildBuyerAsync(tenantId, tenant.BaseCurrency);
        if ((tenant.Capabilities & TenantCapability.Carrier) != 0)
            carrier = await BuildCarrierAsync(tenantId, tenant.Name);

        return Ok(new DashboardDto(seller, buyer, carrier));
    }

    private async Task<SellerDashboardDto> BuildSellerAsync(Guid tenantId, string baseCurrency)
    {
        var monthStart = MonthStart();

        // Seller's own orders + invoices (query filter already scopes to tenant).
        var orders = await _db.Orders.AsNoTracking().ToListAsync();
        var invoices = await _db.Invoices.AsNoTracking().ToListAsync();

        var buyerIds = orders.Select(o => o.BuyerTenantId).Distinct().ToList();
        var buyerNames = await _db.Tenants.Where(t => buyerIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name);

        var awaitingConfirmation = orders
            .Where(o => o.Status == OrderStatus.Placed)
            .OrderByDescending(o => o.PlacedAt)
            .Take(5).ToList();

        var recentOrders = orders
            .OrderByDescending(o => o.CreatedAt)
            .Take(5).ToList();

        var unpaidInvoices = invoices
            .Where(i => i.Status == InvoiceStatus.Issued)
            .OrderByDescending(i => i.IssueDate)
            .Take(5).ToList();

        var fulfilled = orders
            .Where(o => o.Status == OrderStatus.Fulfilled && o.FulfilledAt >= monthStart)
            .ToList();

        return new SellerDashboardDto(
            OrdersAwaitingConfirmation: orders.Count(o => o.Status == OrderStatus.Placed),
            OrdersInProgress: orders.Count(o => o.Status == OrderStatus.Confirmed),
            OrdersFulfilledThisMonth: fulfilled.Count,
            RevenueThisMonth: fulfilled.Sum(o => o.Total),
            BaseCurrency: baseCurrency,
            UnpaidInvoices: invoices.Count(i => i.Status == InvoiceStatus.Issued),
            OutstandingAmount: invoices.Where(i => i.Status == InvoiceStatus.Issued).Sum(i => i.Total),
            RecentOrders: recentOrders.Select(o => SellerOrder(o, buyerNames)).ToList(),
            PendingConfirmation: awaitingConfirmation.Select(o => SellerOrder(o, buyerNames)).ToList(),
            UnpaidInvoicesList: unpaidInvoices.Select(i => new InvoiceSummaryDto(
                i.Id, i.InvoiceNumber, i.OrderId, i.Status.ToString(),
                i.Currency, i.Total, i.IssueDate,
                i.BuyerName, i.FiscalStatus.ToString())).ToList());
    }

    private static OrderSummaryDto SellerOrder(Order o, Dictionary<Guid, string> buyerNames) =>
        new(o.Id, o.OrderNumber, o.TenantId, o.BuyerTenantId,
            o.Status.ToString(), o.Currency, o.Total, o.CreatedAt, o.PlacedAt,
            buyerNames.GetValueOrDefault(o.BuyerTenantId, "Unknown buyer"));

    private async Task<BuyerDashboardDto> BuildBuyerAsync(Guid tenantId, string baseCurrency)
    {
        var monthStart = MonthStart();

        // Buyer's orders/invoices live on the seller's tenant; bypass filter and scope by BuyerTenantId.
        var orders = await _db.Orders.IgnoreQueryFilters().AsNoTracking()
            .Where(o => o.BuyerTenantId == tenantId).ToListAsync();
        var invoices = await _db.Invoices.IgnoreQueryFilters().AsNoTracking()
            .Where(i => i.BuyerTenantId == tenantId).ToListAsync();

        var sellerIds = orders.Select(o => o.TenantId).Distinct().ToList();
        var sellerNames = await _db.Tenants.Where(t => sellerIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name);

        var draftOrders = orders
            .Where(o => o.Status == OrderStatus.Draft)
            .OrderByDescending(o => o.CreatedAt)
            .Take(5).ToList();

        var recentOrders = orders
            .OrderByDescending(o => o.CreatedAt)
            .Take(5).ToList();

        var invoicesDue = invoices
            .Where(i => i.Status == InvoiceStatus.Issued)
            .OrderByDescending(i => i.IssueDate)
            .Take(5).ToList();

        var fulfilled = orders
            .Where(o => o.Status == OrderStatus.Fulfilled && o.FulfilledAt >= monthStart)
            .ToList();

        return new BuyerDashboardDto(
            DraftOrders: orders.Count(o => o.Status == OrderStatus.Draft),
            OrdersAwaitingConfirmation: orders.Count(o => o.Status == OrderStatus.Placed),
            OrdersAwaitingDelivery: orders.Count(o => o.Status == OrderStatus.Confirmed),
            OrdersFulfilledThisMonth: fulfilled.Count,
            SpendThisMonth: fulfilled.Sum(o => o.Total),
            BaseCurrency: baseCurrency,
            InvoicesAwaitingPayment: invoices.Count(i => i.Status == InvoiceStatus.Issued),
            AmountDue: invoices.Where(i => i.Status == InvoiceStatus.Issued).Sum(i => i.Total),
            RecentOrders: recentOrders.Select(o => BuyerOrder(o, sellerNames)).ToList(),
            DraftOrdersList: draftOrders.Select(o => BuyerOrder(o, sellerNames)).ToList(),
            InvoicesAwaitingPaymentList: invoicesDue.Select(i => new InvoiceSummaryDto(
                i.Id, i.InvoiceNumber, i.OrderId, i.Status.ToString(),
                i.Currency, i.Total, i.IssueDate,
                i.SellerName, i.FiscalStatus.ToString())).ToList());
    }

    private static OrderSummaryDto BuyerOrder(Order o, Dictionary<Guid, string> sellerNames) =>
        new(o.Id, o.OrderNumber, o.TenantId, o.BuyerTenantId,
            o.Status.ToString(), o.Currency, o.Total, o.CreatedAt, o.PlacedAt,
            sellerNames.GetValueOrDefault(o.TenantId, "Unknown seller"));

    private async Task<CarrierDashboardDto> BuildCarrierAsync(Guid tenantId, string carrierName)
    {
        var monthStart = MonthStart();

        var shipments = await _db.Shipments.IgnoreQueryFilters().AsNoTracking()
            .Where(s => s.CarrierTenantId == tenantId).ToListAsync();

        var pending = shipments
            .Where(s => s.Status == ShipmentStatus.Pending)
            .OrderByDescending(s => s.CreatedAt)
            .Take(5).ToList();

        var active = shipments
            .Where(s => s.Status == ShipmentStatus.PickedUp
                     || s.Status == ShipmentStatus.InTransit
                     || s.Status == ShipmentStatus.OutForDelivery)
            .OrderByDescending(s => s.CreatedAt)
            .Take(5).ToList();

        var delivered = shipments
            .Where(s => s.Status == ShipmentStatus.Delivered && s.DeliveredAt >= monthStart)
            .ToList();

        List<ShipmentSummaryDto> Map(List<Shipment> rows) => rows.Select(s =>
            new ShipmentSummaryDto(
                s.Id, s.ShipmentNumber, s.OrderId, s.CarrierTenantId,
                carrierName, s.Status.ToString(), s.Method.ToString(),
                s.DeliveryContactName, s.DeliveryAddress,
                s.CreatedAt, s.DeliveredAt)).ToList();

        return new CarrierDashboardDto(
            ShipmentsPendingAcceptance: shipments.Count(s => s.Status == ShipmentStatus.Pending),
            ShipmentsInFlight: shipments.Count(s =>
                s.Status == ShipmentStatus.PickedUp
                || s.Status == ShipmentStatus.InTransit
                || s.Status == ShipmentStatus.OutForDelivery),
            ShipmentsDeliveredThisMonth: delivered.Count,
            PendingShipments: Map(pending),
            ActiveShipments: Map(active));
    }

    private static DateTimeOffset MonthStart()
    {
        var now = DateTime.UtcNow;
        return new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
    }
}