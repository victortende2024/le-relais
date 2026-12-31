import { useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { downloadInvoicePdf, getInvoice } from "../api/invoices";
import type { InitiatePaymentResponse } from "../api/payments";
import {
  initiatePayment,
  paymentsForInvoice,
  simulateOutcome,
 
} from "../api/payments";
import { useAuth } from "../contexts/AuthContext";

const invoiceStatusClass: Record<string, string> = {
  Draft:  "badge badge-neutral",
  Issued: "badge badge-info",
  Paid:   "badge badge-success",
  Voided: "badge badge-danger",
};

export default function InvoiceDetail() {
  const { id } = useParams<{ id: string }>();
  const nav = useNavigate();
  const qc = useQueryClient();
  const { user } = useAuth();
  const [downloading, setDownloading] = useState(false);

  const [method, setMethod] = useState<"EcoCash" | "OneMoney">("EcoCash");
  const [payment, setPayment] = useState<InitiatePaymentResponse | null>(null);
  const [payError, setPayError] = useState<string | null>(null);

  const { data, isLoading, error } = useQuery({
    queryKey: ["invoice", id],
    queryFn: () => getInvoice(id!),
    enabled: !!id,
  });

  const paymentsQuery = useQuery({
    queryKey: ["payments-for-invoice", id],
    queryFn: () => paymentsForInvoice(id!),
    enabled: !!id,
  });

  const initiateMutation = useMutation({
    mutationFn: () => initiatePayment(id!, method),
    onSuccess: (res) => {
      if (!res.success) {
        setPayError(res.error ?? "Could not initiate payment.");
        return;
      }
      setPayment(res);
      setPayError(null);
    },
    onError: (e: any) =>
      setPayError(e?.response?.data?.error ?? "Could not initiate payment."),
  });

  const simulateMutation = useMutation({
    mutationFn: (outcome: "success" | "failure") =>
      simulateOutcome(payment!.paymentId!, outcome),
    onSuccess: () => {
      setPayment(null);
      setPayError(null);
      qc.invalidateQueries({ queryKey: ["invoice", id] });
      qc.invalidateQueries({ queryKey: ["payments-for-invoice", id] });
      qc.invalidateQueries({ queryKey: ["invoices-issued"] });
      qc.invalidateQueries({ queryKey: ["invoices-received"] });
    },
    onError: (e: any) =>
      setPayError(e?.response?.data?.error ?? "Simulation failed."),
  });

  if (isLoading) return <div className="loading">Loading…</div>;
  if (error || !data) return <div className="page"><p className="error">Invoice not found.</p></div>;

  const isSeller = data.tenantId === user?.tenantId;
  const isBuyer = data.buyerTenantId === user?.tenantId;
  const role = isSeller ? "Seller" : "Buyer";
  const canPay = isBuyer && data.status === "Issued";

  const handleDownload = async () => {
    setDownloading(true);
    try {
      await downloadInvoicePdf(data);
    } finally {
      setDownloading(false);
    }
  };

  return (
    <div className="page">
      <div className="order-header">
        <div>
          <button className="btn btn-ghost btn-sm" onClick={() => nav(-1)}>
            ← Back
          </button>
          <h2 style={{ marginTop: 8 }}>Invoice {data.invoiceNumber}</h2>
          <div className="muted small">
            {role} · {isSeller ? `issued to ${data.buyerName}` : `from ${data.sellerName}`} ·{" "}
            {new Date(data.issueDate).toLocaleString()}
          </div>
        </div>
        <span className={invoiceStatusClass[data.status] ?? "badge badge-neutral"}>
          {data.status}
        </span>
      </div>

      {data.status === "Paid" && data.paidAt && (
        <div className="paid-banner">
          <div className="paid-banner-icon">✓</div>
          <div>
            <strong>Invoice paid</strong>
            <div className="muted small">
              on {new Date(data.paidAt).toLocaleString()}
            </div>
          </div>
        </div>
      )}

      {canPay && (
        <div className="panel pay-panel">
          <h3 className="panel-title">Pay this invoice</h3>

          {!payment ? (
            <>
              <div className="pay-amount">
                <span className="muted">Amount due</span>
                <strong>{data.currency} {data.total.toFixed(2)}</strong>
              </div>

              <label className="form-label">
                Payment method
                <select
                  value={method}
                  onChange={(e) => setMethod(e.target.value as "EcoCash" | "OneMoney")}
                >
                  <option value="EcoCash">EcoCash</option>
                  <option value="OneMoney">OneMoney</option>
                </select>
              </label>

              <button
                className="btn btn-primary"
                onClick={() => initiateMutation.mutate()}
                disabled={initiateMutation.isPending}
              >
                {initiateMutation.isPending ? "Initiating…" : `Pay with ${method}`}
              </button>
            </>
          ) : (
            <>
              <div className="paid-banner paid-banner-pending">
                <div className="paid-banner-icon">…</div>
                <div>
                  <strong>Payment initiated</strong>
                  <div className="muted small">Reference: {payment.reference}</div>
                  {payment.instructions && (
                    <div className="muted small">{payment.instructions}</div>
                  )}
                </div>
              </div>

              <p className="muted small" style={{ marginTop: 12 }}>
                In production the user would now be redirected to Paynow or receive a
                USSD prompt. For the demo, simulate the gateway callback below.
              </p>

              <div className="simulate-buttons">
                <button
                  className="btn btn-primary"
                  onClick={() => simulateMutation.mutate("success")}
                  disabled={simulateMutation.isPending}
                >
                  {simulateMutation.isPending ? "Processing…" : "Simulate success"}
                </button>
                <button
                  className="btn btn-outline-danger"
                  onClick={() => simulateMutation.mutate("failure")}
                  disabled={simulateMutation.isPending}
                >
                  Simulate failure
                </button>
              </div>
            </>
          )}

          {payError && <div className="error" style={{ marginTop: 12 }}>{payError}</div>}
        </div>
      )}

      {isSeller && data.status === "Issued" && (
        <div className="panel" style={{ borderStyle: "dashed" }}>
          <p className="muted small" style={{ margin: 0 }}>
            Waiting for the buyer to pay. Once payment clears, this invoice will move to <strong>Paid</strong> and the stock reservations will be committed.
          </p>
        </div>
      )}

      <div className="order-grid">
        <div className="order-main">
          <div className="panel">
            <h3 className="panel-title">Parties</h3>
            <div className="parties">
              <div>
                <div className="muted small">FROM</div>
                <div className="party-name">{data.sellerName}</div>
              </div>
              <div>
                <div className="muted small">BILL TO</div>
                <div className="party-name">{data.buyerName}</div>
              </div>
            </div>
          </div>

          <div className="panel">
            <h3 className="panel-title">Lines</h3>
            <table className="lines-table">
              <thead>
                <tr>
                  <th>Product</th>
                  <th>Qty</th>
                  <th>Unit price</th>
                  <th>Total</th>
                </tr>
              </thead>
              <tbody>
                {data.lines.map((l) => (
                  <tr key={l.id}>
                    <td>
                      <strong>{l.productName}</strong>
                      <div className="muted small">{l.productSku}</div>
                    </td>
                    <td>{l.quantity}</td>
                    <td>{data.currency} {l.unitPrice.toFixed(2)}</td>
                    <td><strong>{data.currency} {l.lineTotal.toFixed(2)}</strong></td>
                  </tr>
                ))}
              </tbody>
            </table>
            <div className="totals">
              <div className="totals-row">
                <span className="muted">Subtotal</span>
                <span>{data.currency} {data.subtotal.toFixed(2)}</span>
              </div>
              {data.taxAmount > 0 && (
                <div className="totals-row">
                  <span className="muted">Tax</span>
                  <span>{data.currency} {data.taxAmount.toFixed(2)}</span>
                </div>
              )}
              <div className="totals-row totals-grand">
                <span>Total</span>
                <strong>{data.currency} {data.total.toFixed(2)}</strong>
              </div>
            </div>
          </div>

          {paymentsQuery.data && paymentsQuery.data.length > 0 && (
            <div className="panel">
              <h3 className="panel-title">Payment attempts</h3>
              <table className="lines-table">
                <thead>
                  <tr>
                    <th>Reference</th>
                    <th>Method</th>
                    <th>Status</th>
                    <th>When</th>
                  </tr>
                </thead>
                <tbody>
                  {paymentsQuery.data.map((p) => (
                    <tr key={p.id}>
                      <td><code className="mono">{p.reference}</code></td>
                      <td>{p.method}</td>
                      <td>
                        <span className={`badge badge-payment-${p.status.toLowerCase()}`}>
                          {p.status}
                        </span>
                        {p.failureReason && (
                          <div className="muted small">{p.failureReason}</div>
                        )}
                      </td>
                      <td>{new Date(p.createdAt).toLocaleString()}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>

        <div className="order-side">
          <div className="panel">
            <h3 className="panel-title">Actions</h3>
            <div className="actions-stack">
              <button
                className="btn btn-primary"
                onClick={handleDownload}
                disabled={downloading}
              >
                {downloading ? "Generating…" : "Download PDF"}
              </button>
              <button
                className="btn btn-outline"
                onClick={() => nav(`/orders/${data.orderId}`)}
              >
                View order {data.orderNumber}
              </button>
            </div>
          </div>

          <div className="panel">
            <h3 className="panel-title">Details</h3>
            <div className="detail-row">
              <span className="muted">PO number</span>
              <span>{data.purchaseOrderNumber ?? "—"}</span>
            </div>
            <div className="detail-row">
              <span className="muted">Issue date</span>
              <span>{new Date(data.issueDate).toLocaleDateString()}</span>
            </div>
            {data.dueDate && (
              <div className="detail-row">
                <span className="muted">Due date</span>
                <span>{new Date(data.dueDate).toLocaleDateString()}</span>
              </div>
            )}
            <div className="detail-row">
              <span className="muted">Currency</span>
              <span>{data.currency}</span>
            </div>
          </div>

          <div className="panel">
            <h3 className="panel-title">Fiscal</h3>
            <div className="fiscal-row">
              <span className="badge badge-warning">
                {data.fiscalStatus === "NotSubmitted"
                  ? "FDMS not submitted (Phase 2)"
                  : data.fiscalStatus}
              </span>
            </div>
            {data.fiscalDeviceSerial && (
              <div className="detail-row">
                <span className="muted">Device</span>
                <span className="mono">{data.fiscalDeviceSerial}</span>
              </div>
            )}
            {data.receiptGlobalNo && (
              <div className="detail-row">
                <span className="muted">Receipt</span>
                <span className="mono">{data.receiptGlobalNo}</span>
              </div>
            )}
            {data.qrCodeUrl && (
              <div className="detail-row">
                <span className="muted">Verify</span>
                <a href={data.qrCodeUrl} target="_blank" rel="noreferrer" className="link">
                  ZIMRA verification
                </a>
              </div>
            )}
            <p className="muted small" style={{ marginTop: 10 }}>
              Fiscal fields are present but not submitted. Live ZIMRA FDMS
              submission is Phase 2.
            </p>
          </div>
        </div>
      </div>
    </div>
  );
}