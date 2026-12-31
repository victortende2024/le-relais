import { api } from "./client";

export type CarrierSummary = {
  id: string;
  carrierTenantId: string;
  carrierName: string;
  status: string;
  createdAt: string;
};

export async function listCarriers(): Promise<CarrierSummary[]> {
  const { data } = await api.get<CarrierSummary[]>("/carriers");
  return data;
}

export async function addCarrier(carrierEmail: string, notes?: string) {
  const { data } = await api.post<{ relationshipId: string }>("/carriers", {
    carrierEmail,
    notes,
  });
  return data;
}

export async function removeCarrier(id: string) {
  await api.delete(`/carriers/${id}`);
}