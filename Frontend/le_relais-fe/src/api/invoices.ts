import { api } from "./client";

export type InvoiceSummary = {
  id: string;
  invoiceNumber: string;
  orderId: string;
  status: string;
  currency: string;
  total: number;
  issueDate: string;
  counterpartyName: string;
  fiscalStatus: string;
};

export type InvoiceLine = {
  id: string;
  productSku: string;
  productName: string;
  unitOfMeasure: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
  taxRate: number;
  taxAmount: number;
};

export type InvoiceDetail = {
  id: string;
  invoiceNumber: string;
  orderId: string;
  orderNumber: string;
  tenantId: string;
  buyerTenantId: string;
  sellerName: string;
  sellerAddress: string | null;
  sellerTaxId: string | null;
  buyerName: string;
  buyerAddress: string | null;
  buyerTaxId: string | null;
  status: string;
  currency: string;
  baseCurrency: string;
  subtotal: number;
  taxAmount: number;
  total: number;
  purchaseOrderNumber: string | null;
  notes: string | null;
  issueDate: string;
  dueDate: string | null;
  createdAt: string;
  paidAt: string | null;
  voidedAt: string | null;
  fiscalStatus: string;
  fiscalDeviceSerial: string | null;
  receiptGlobalNo: string | null;
  fiscalDayNo: number | null;
  qrCodeUrl: string | null;
  fiscalSubmittedAt: string | null;
  lines: InvoiceLine[];
};

export async function issuedInvoices(): Promise<InvoiceSummary[]> {
  const { data } = await api.get<InvoiceSummary[]>("/invoices/issued");
  return data;
}

export async function receivedInvoices(): Promise<InvoiceSummary[]> {
  const { data } = await api.get<InvoiceSummary[]>("/invoices/received");
  return data;
}

export async function getInvoice(id: string): Promise<InvoiceDetail> {
  const { data } = await api.get<InvoiceDetail>(`/invoices/${id}`);
  return data;
}

export async function downloadInvoicePdf(invoice: InvoiceDetail): Promise<void> {
  const { data } = await api.get<Blob>(`/invoices/${invoice.id}/pdf`, {
    responseType: "blob",
  });
  const url = URL.createObjectURL(data);
  const a = document.createElement("a");
  a.href = url;
  a.download = `${invoice.invoiceNumber}.pdf`;
  document.body.appendChild(a);
  a.click();
  a.remove();
  URL.revokeObjectURL(url);
}