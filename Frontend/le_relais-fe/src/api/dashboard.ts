import { api } from "./client";
import type { OrderSummary } from "./orders";
import type { InvoiceSummary } from "./invoices";
import type { ShipmentSummary } from "./shipments";

export type SellerDashboard = {
  ordersAwaitingConfirmation: number;
  ordersInProgress: number;
  ordersFulfilledThisMonth: number;
  revenueThisMonth: number;
  baseCurrency: string;
  unpaidInvoices: number;
  outstandingAmount: number;
  recentOrders: OrderSummary[];
  pendingConfirmation: OrderSummary[];
  unpaidInvoicesList: InvoiceSummary[];
};

export type BuyerDashboard = {
  draftOrders: number;
  ordersAwaitingConfirmation: number;
  ordersAwaitingDelivery: number;
  ordersFulfilledThisMonth: number;
  spendThisMonth: number;
  baseCurrency: string;
  invoicesAwaitingPayment: number;
  amountDue: number;
  recentOrders: OrderSummary[];
  draftOrdersList: OrderSummary[];
  invoicesAwaitingPaymentList: InvoiceSummary[];
};

export type CarrierDashboard = {
  shipmentsPendingAcceptance: number;
  shipmentsInFlight: number;
  shipmentsDeliveredThisMonth: number;
  pendingShipments: ShipmentSummary[];
  activeShipments: ShipmentSummary[];
};

export type Dashboard = {
  seller: SellerDashboard | null;
  buyer: BuyerDashboard | null;
  carrier: CarrierDashboard | null;
};

export async function fetchDashboard(): Promise<Dashboard> {
  const { data } = await api.get<Dashboard>("/dashboard");
  return data;
}