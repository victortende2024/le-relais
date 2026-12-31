namespace LeRelais.Api.Contracts;

public record SellerDashboardDto(
    int OrdersAwaitingConfirmation,
    int OrdersInProgress,
    int OrdersFulfilledThisMonth,
    decimal RevenueThisMonth,
    string BaseCurrency,
    int UnpaidInvoices,
    decimal OutstandingAmount,
    List<OrderSummaryDto> RecentOrders,
    List<OrderSummaryDto> PendingConfirmation,
    List<InvoiceSummaryDto> UnpaidInvoicesList);

public record BuyerDashboardDto(
    int DraftOrders,
    int OrdersAwaitingConfirmation,
    int OrdersAwaitingDelivery,
    int OrdersFulfilledThisMonth,
    decimal SpendThisMonth,
    string BaseCurrency,
    int InvoicesAwaitingPayment,
    decimal AmountDue,
    List<OrderSummaryDto> RecentOrders,
    List<OrderSummaryDto> DraftOrdersList,
    List<InvoiceSummaryDto> InvoicesAwaitingPaymentList);

public record CarrierDashboardDto(
    int ShipmentsPendingAcceptance,
    int ShipmentsInFlight,
    int ShipmentsDeliveredThisMonth,
    List<ShipmentSummaryDto> PendingShipments,
    List<ShipmentSummaryDto> ActiveShipments);

public record DashboardDto(
    SellerDashboardDto? Seller,
    BuyerDashboardDto? Buyer,
    CarrierDashboardDto? Carrier);
