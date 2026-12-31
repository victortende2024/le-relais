import { api } from "./client";

export type OrderSummary = {
  id: string;
  orderNumber: string;
  tenantId: string;
  buyerTenantId: string;
  status: string;
  currency: string;
  total: number;
  createdAt: string;
  placedAt: string | null;
  counterpartyName: string;
};

export type OrderLine = {
  id: string;
  productId: string;
  productSku: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
  reservationId: string | null;
};

export type OrderDetail = {
  id: string;
  orderNumber: string;
  tenantId: string;
  buyerTenantId: string;
  status: string;
  currency: string;
  subtotal: number;
  total: number;
  purchaseOrderNumber: string | null;
  notes: string | null;
  createdAt: string;
  placedAt: string | null;
  confirmedAt: string | null;
  fulfilledAt: string | null;
  cancelledAt: string | null;
  lines: OrderLine[];
  sellerName: string;
  buyerName: string;
   invoiceId: string | null;
    invoiceStatus: string | null; 
     shipmentId: string | null;
  shipmentStatus: string | null;
  shipmentNumber: string | null;
};

export type OrderHistory = {
  id: string;
  fromStatus: string;
  toStatus: string;
  changedByUserId: string;
  changedByRole: string;
  reason: string | null;
  changedAt: string;
};

export async function createOrder(payload: {
  sellerTenantId: string;
  lines: { productId: string; quantity: number }[];
  purchaseOrderNumber?: string;
  notes?: string;
}) {
  const { data } = await api.post<{ orderId: string }>("/orders", payload);
  return data;
}

export async function placeOrder(id: string) {
  const { data } = await api.post<{ orderId: string }>(`/orders/${id}/place`);
  return data;
}

export async function confirmOrder(id: string) {
  const { data } = await api.post<{ orderId: string }>(`/orders/${id}/confirm`);
  return data;
}

export async function cancelOrder(id: string, reason: string) {
  const { data } = await api.post<{ orderId: string }>(`/orders/${id}/cancel`, { reason });
  return data;
}

export async function getOrder(id: string): Promise<OrderDetail> {
  const { data } = await api.get<OrderDetail>(`/orders/${id}`);
  return data;
}

export async function orderHistory(id: string): Promise<OrderHistory[]> {
  const { data } = await api.get<OrderHistory[]>(`/orders/${id}/history`);
  return data;
}

export async function buyingOrders(): Promise<OrderSummary[]> {
  const { data } = await api.get<OrderSummary[]>("/orders/buying");
  return data;
}

export async function sellingOrders(): Promise<OrderSummary[]> {
  const { data } = await api.get<OrderSummary[]>("/orders/selling");
  return data;
}