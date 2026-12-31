import { api } from "./client";

export type InitiatePaymentResponse = {
  success: boolean;
  paymentId: string | null;
  reference: string | null;
  redirectUrl: string | null;
  instructions: string | null;
  error: string | null;
};

export type PaymentSummary = {
  id: string;
  reference: string;
  status: string;
  method: string;
  amount: number;
  currency: string;
  createdAt: string;
  completedAt: string | null;
  failureReason: string | null;
};

export async function initiatePayment(invoiceId: string, method: string) {
  const { data } = await api.post<InitiatePaymentResponse>("/payments/initiate", {
    invoiceId,
    method,
  });
  return data;
}

export async function simulateOutcome(paymentId: string, outcome: "success" | "failure") {
  const { data } = await api.post(`/payments/${paymentId}/simulate`, { outcome });
  return data;
}

export async function paymentsForInvoice(invoiceId: string): Promise<PaymentSummary[]> {
  const { data } = await api.get<PaymentSummary[]>(`/payments/for-invoice/${invoiceId}`);
  return data;
}