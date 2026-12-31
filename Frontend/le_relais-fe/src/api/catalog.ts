import { api } from "./client";

export type CatalogItem = {
  productId: string;
  sellerTenantId: string;
  sellerName: string;
  sku: string;
  name: string;
  unitPrice: number;
  currency: string;
  availableToPromise: number;
};

export async function browseCatalog(search?: string): Promise<CatalogItem[]> {
  const { data } = await api.get<CatalogItem[]>("/catalog", { params: { search } });
  return data;
}