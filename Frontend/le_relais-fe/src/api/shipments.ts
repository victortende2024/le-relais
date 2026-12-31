import { api } from "./client";

export type ShipmentSummary = {
  id: string;
  shipmentNumber: string;
  orderId: string;
  carrierTenantId: string;
  carrierName: string;
  status: string;
  method: string;
  deliveryContactName: string;
  deliveryAddress: string;
  createdAt: string;
  deliveredAt: string | null;
};

export type ShipmentDetail = {
  id: string;
  shipmentNumber: string;
  orderId: string;
  orderNumber: string;
  tenantId: string;
  sellerName: string;
  carrierTenantId: string;
  carrierName: string;
  status: string;
  method: string;
  pickupContactName: string;
  pickupContactPhone: string;
  pickupAddress: string;
  deliveryContactName: string;
  deliveryContactPhone: string;
  deliveryAddress: string;
  notes: string | null;
  proofOfDeliveryName: string | null;
  proofOfDeliveryNote: string | null;
  createdAt: string;
  carrierAssignedAt: string | null;
  pickedUpAt: string | null;
  deliveredAt: string | null;
  failedAt: string | null;
  cancelledAt: string | null;
};

export type ShipmentHistory = {
  id: string;
  fromStatus: string;
  toStatus: string;
  actorParty: string;
  changedByRole: string;
  reason: string | null;
  changedAt: string;
};

export async function createShipment(payload: {
  orderId: string;
  carrierTenantId: string;
  pickupContactName: string;
  pickupContactPhone: string;
  pickupAddress: string;
  deliveryContactName: string;
  deliveryContactPhone: string;
  deliveryAddress: string;
  notes?: string;
}) {
  const { data } = await api.post<{ shipmentId: string }>("/shipments", payload);
  return data;
}

export async function sellingShipments(): Promise<ShipmentSummary[]> {
  const { data } = await api.get<ShipmentSummary[]>("/shipments/selling");
  return data;
}

export async function carrierShipments(): Promise<ShipmentSummary[]> {
  const { data } = await api.get<ShipmentSummary[]>("/shipments/carrier");
  return data;
}

export async function getShipment(id: string): Promise<ShipmentDetail> {
  const { data } = await api.get<ShipmentDetail>(`/shipments/${id}`);
  return data;
}

export async function shipmentHistory(id: string): Promise<ShipmentHistory[]> {
  const { data } = await api.get<ShipmentHistory[]>(`/shipments/${id}/history`);
  return data;
}

export async function acceptShipment(id: string) {
  await api.post(`/shipments/${id}/accept`);
}
export async function pickupShipment(id: string) {
  await api.post(`/shipments/${id}/pickup`);
}
export async function deliverShipment(id: string, proofName: string, proofNote?: string) {
  await api.post(`/shipments/${id}/deliver`, { proofName, proofNote });
}
export async function failShipment(id: string, reason: string) {
  await api.post(`/shipments/${id}/fail`, { reason });
}
export async function cancelShipment(id: string, reason: string) {
  await api.post(`/shipments/${id}/cancel`, { reason });
}