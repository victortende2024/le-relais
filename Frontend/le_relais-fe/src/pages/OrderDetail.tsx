import { useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  cancelOrder,
  confirmOrder,
  getOrder,
  orderHistory,
  placeOrder,
} from "../api/orders";
import { useAuth } from "../contexts/AuthContext";
import OrderStatusBadge from "../components/OrderStatusBadge";
import { createShipment } from "../api/shipments";
import { listCarriers } from "../api/carriers";
import type { CarrierSummary } from "../api/carriers";

export default function OrderDetail() {
  const { id } = useParams<{ id: string }>();
  const nav = useNavigate();
  const qc = useQueryClient();
  const { user } = useAuth();

  // ---------- ALL HOOKS FIRST (before any early return) ----------
  const orderQuery = useQuery({
    queryKey: ["order", id],
    queryFn: () => getOrder(id!),
    enabled: !!id,
  });
  const historyQuery = useQuery({
    queryKey: ["order-history", id],
    queryFn: () => orderHistory(id!),
    enabled: !!id,
  });

  const [actionError, setActionError] = useState<string | null>(null);
  const [showShipModal, setShowShipModal] = useState(false);
  const [carrierId, setCarrierId] = useState("");
  const [pickupContact, setPickupContact] = useState("");
  const [pickupPhone, setPickupPhone] = useState("");
  const [pickupAddr, setPickupAddr] = useState("");
  const [deliveryContact, setDeliveryContact] = useState("");
  const [deliveryPhone, setDeliveryPhone] = useState("");
  const [deliveryAddr, setDeliveryAddr] = useState("");
  const [shipNotes, setShipNotes] = useState("");

  const carriersQuery = useQuery({
    queryKey: ["carriers"],
    queryFn: listCarriers,
    enabled: showShipModal,
  });

  const refresh = () => {
    qc.invalidateQueries({ queryKey: ["order", id] });
    qc.invalidateQueries({ queryKey: ["order-history", id] });
    qc.invalidateQueries({ queryKey: ["catalog"] });
    qc.invalidateQueries({ queryKey: ["orders-buying"] });
    qc.invalidateQueries({ queryKey: ["orders-selling"] });
    qc.invalidateQueries({ queryKey: ["shipments-selling"] });
    qc.invalidateQueries({ queryKey: ["invoices-issued"] });
    qc.invalidateQueries({ queryKey: ["invoices-received"] });
  };

  const placeMutation = useMutation({
    mutationFn: () => placeOrder(id!),
    onSuccess: refresh,
    onError: (e: any) =>
      setActionError(e?.response?.data?.error ?? "Could not place order."),
  });
  const confirmMutation = useMutation({
    mutationFn: () => confirmOrder(id!),
    onSuccess: refresh,
    onError: (e: any) =>
      setActionError(e?.response?.data?.error ?? "Could not confirm order."),
  });
  const cancelMutation = useMutation({
    mutationFn: (reason: string) => cancelOrder(id!, reason),
    onSuccess: refresh,
    onError: (e: any) =>
      setActionError(e?.response?.data?.error ?? "Could not cancel order."),
  });
  const shipMutation = useMutation({
    mutationFn: () =>
      createShipment({
        orderId: orderQuery.data!.id,
        carrierTenantId: carrierId,
        pickupContactName: pickupContact,
        pickupContactPhone: pickupPhone,
        pickupAddress: pickupAddr,
        deliveryContactName: deliveryContact,
        deliveryContactPhone: deliveryPhone,
        deliveryAddress: deliveryAddr,
        notes: shipNotes || undefined,
      }),
    onSuccess: (res) => {
      refresh();
      setShowShipModal(false);
      nav(`/shipments/${res.shipmentId}`);
    },
    onError: (e: any) =>
      setActionError(e?.response?.data?.error ?? "Could not create shipment."),
  });

  // ---------- EARLY RETURNS (after all hooks) ----------
  if (orderQuery.isLoading) return <div className="loading">Loading…</div>;
  if (orderQuery.error || !orderQuery.data) {
    return <div className="page"><p className="error">Order not found.</p></div>;
  }

  const order = orderQuery.data;
  const isBuyer = order.buyerTenantId === user?.tenantId;
  const isSeller = order.tenantId === user?.tenantId;
  const role = isSeller ? "Seller" : isBuyer ? "Buyer" : "Viewer";

  const canPlace = isBuyer && order.status === "Draft";
  const canConfirm = isSeller && order.status === "Placed";
  const canCancel =
    (isBuyer || isSeller) &&
    (order.status === "Draft" || order.status === "Placed" || order.status === "Confirmed");
  const canShip = isSeller && order.status === "Confirmed" && !order.shipmentId;

  const hasAnyButton =
    canPlace || canConfirm || canCancel || canShip ||
    !!order.invoiceId || !!order.shipmentId;

  return (
    <div className="page">
      <div className="order-header">
        <div>
          <button className="btn btn-ghost btn-sm" onClick={() => nav(-1)}>
            ← Back
          </button>
          <h2 style={{ marginTop: 8 }}>Order {order.orderNumber}</h2>
          <div className="muted small">
            {role} · {isBuyer ? `from ${order.sellerName}` : `to ${order.buyerName}`} ·{" "}
            {new Date(order.createdAt).toLocaleString()}
          </div>
        </div>
        <OrderStatusBadge status={order.status} />
      </div>

      <div className="order-grid">
        <div className="order-main">
          <div className="panel">
            <h3 className="panel-title">Lines</h3>
            <table className="lines-table">
              <thead>
                <tr>
                  <th>Product</th>
                  <th>Qty</th>
                  <th>Unit price</th>
                  <th>Total</th>
                  <th>Reservation</th>
                </tr>
              </thead>
              <tbody>
                {order.lines.map((line) => (
                  <tr key={line.id}>
                    <td>
                      <strong>{line.productName}</strong>
                      <div className="muted small">{line.productSku}</div>
                    </td>
                    <td>{line.quantity}</td>
                    <td>{order.currency} {line.unitPrice.toFixed(2)}</td>
                    <td><strong>{order.currency} {line.lineTotal.toFixed(2)}</strong></td>
                    <td>
                      {line.reservationId ? (
                        <code className="mono">{line.reservationId.slice(0, 8)}…</code>
                      ) : (
                        <span className="muted small">—</span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            <div className="totals">
              <div className="totals-row">
                <span className="muted">Subtotal</span>
                <span>{order.currency} {order.subtotal.toFixed(2)}</span>
              </div>
              <div className="totals-row totals-grand">
                <span>Total</span>
                <strong>{order.currency} {order.total.toFixed(2)}</strong>
              </div>
            </div>
          </div>

          {(order.purchaseOrderNumber || order.notes) && (
            <div className="panel">
              <h3 className="panel-title">Details</h3>
              {order.purchaseOrderNumber && (
                <div className="detail-row">
                  <span className="muted">PO number</span>
                  <span>{order.purchaseOrderNumber}</span>
                </div>
              )}
              {order.notes && (
                <div className="detail-row detail-row-tall">
                  <span className="muted">Notes</span>
                  <span>{order.notes}</span>
                </div>
              )}
            </div>
          )}
        </div>

        <div className="order-side">
          <div className="panel">
            <h3 className="panel-title">Actions</h3>
            <div className="actions-stack">
              {canPlace && (
                <button
                  className="btn btn-primary"
                  disabled={placeMutation.isPending}
                  onClick={() => placeMutation.mutate()}
                >
                  {placeMutation.isPending ? "Placing…" : "Place order"}
                </button>
              )}
              {canConfirm && (
                <button
                  className="btn btn-primary"
                  disabled={confirmMutation.isPending}
                  onClick={() => confirmMutation.mutate()}
                >
                  {confirmMutation.isPending ? "Confirming…" : "Confirm order"}
                </button>
              )}

              {order.invoiceId && order.invoiceStatus === "Issued" && isBuyer && (
                <button
                  className="btn btn-primary"
                  onClick={() => nav(`/invoices/${order.invoiceId}`)}
                >
                  Pay invoice
                </button>
              )}
              {order.invoiceId && !(order.invoiceStatus === "Issued" && isBuyer) && (
                <button
                  className="btn btn-outline"
                  onClick={() => nav(`/invoices/${order.invoiceId}`)}
                >
                  View invoice
                </button>
              )}
              {order.invoiceId && order.invoiceStatus === "Paid" && (
                <div className="paid-chip">✓ Invoice paid</div>
              )}

              {canShip && (
                <button
                  className="btn btn-primary"
                  onClick={() => setShowShipModal(true)}
                >
                  Ship this order
                </button>
              )}
              {order.shipmentId && (
                <button
                  className="btn btn-outline"
                  onClick={() => nav(`/shipments/${order.shipmentId}`)}
                >
                  View shipment {order.shipmentNumber}
                  {order.shipmentStatus ? ` (${order.shipmentStatus})` : ""}
                </button>
              )}

              {canCancel && (
                <button
                  className="btn btn-outline-danger"
                  disabled={cancelMutation.isPending}
                  onClick={() => {
                    const reason = window.prompt(
                      "Reason for cancellation",
                      "Cancelled by " + role.toLowerCase()
                    );
                    if (reason) cancelMutation.mutate(reason);
                  }}
                >
                  Cancel order
                </button>
              )}

              {!hasAnyButton && (
                <p className="muted small">
                  {isBuyer && order.status === "Placed"
                    ? "Waiting for seller confirmation."
                    : "No actions available."}
                </p>
              )}
            </div>
            {actionError && (
              <div className="error" style={{ marginTop: 12 }}>{actionError}</div>
            )}
          </div>

          <div className="panel">
            <h3 className="panel-title">Timeline</h3>
            {historyQuery.isLoading && <p className="muted small">Loading…</p>}
            {historyQuery.data && historyQuery.data.length === 0 && (
              <p className="muted small">No status changes yet.</p>
            )}
            <ol className="timeline">
              {historyQuery.data?.map((h) => (
                <li key={h.id} className="timeline-item">
                  <div className="timeline-dot" />
                  <div className="timeline-body">
                    <div className="timeline-status">
                      {h.fromStatus === h.toStatus
                        ? <strong>{h.toStatus}</strong>
                        : <>{h.fromStatus} → <strong>{h.toStatus}</strong></>}
                    </div>
                    <div className="muted small">
                      by {h.changedByRole} ·{" "}
                      {new Date(h.changedAt).toLocaleString()}
                    </div>
                    {h.reason && (
                      <div className="timeline-reason">“{h.reason}”</div>
                    )}
                  </div>
                </li>
              ))}
            </ol>
          </div>
        </div>
      </div>

      {showShipModal && (
        <div className="modal-backdrop" onClick={() => setShowShipModal(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3 className="modal-title">Create shipment</h3>

            <label className="form-label">
              Carrier
              <select value={carrierId} onChange={(e) => setCarrierId(e.target.value)}>
                <option value="">Select a carrier…</option>
                {carriersQuery.data?.map((c: CarrierSummary) => (
                  <option key={c.carrierTenantId} value={c.carrierTenantId}>
                    {c.carrierName}
                  </option>
                ))}
              </select>
            </label>
            {carriersQuery.data && carriersQuery.data.length === 0 && (
              <p className="error small">
                No carriers yet. Add one from the <a href="/carriers" className="link">Carriers</a> page first.
              </p>
            )}

            <h4 className="form-section">Pickup</h4>
            <label className="form-label">
              Contact name
              <input value={pickupContact} onChange={(e) => setPickupContact(e.target.value)} />
            </label>
            <label className="form-label">
              Contact phone
              <input value={pickupPhone} onChange={(e) => setPickupPhone(e.target.value)} />
            </label>
            <label className="form-label">
              Pickup address
              <textarea rows={2} value={pickupAddr} onChange={(e) => setPickupAddr(e.target.value)} />
            </label>

            <h4 className="form-section">Delivery</h4>
            <label className="form-label">
              Contact name
              <input value={deliveryContact} onChange={(e) => setDeliveryContact(e.target.value)} />
            </label>
            <label className="form-label">
              Contact phone
              <input value={deliveryPhone} onChange={(e) => setDeliveryPhone(e.target.value)} />
            </label>
            <label className="form-label">
              Delivery address
              <textarea rows={2} value={deliveryAddr} onChange={(e) => setDeliveryAddr(e.target.value)} />
            </label>

            <label className="form-label">
              Notes (optional)
              <input value={shipNotes} onChange={(e) => setShipNotes(e.target.value)} />
            </label>

            <div className="modal-actions">
              <button className="btn btn-outline" onClick={() => setShowShipModal(false)}>
                Cancel
              </button>
              <button
                className="btn btn-primary"
                disabled={shipMutation.isPending || !carrierId
                  || !pickupContact.trim() || !pickupPhone.trim() || !pickupAddr.trim()
                  || !deliveryContact.trim() || !deliveryPhone.trim() || !deliveryAddr.trim()}
                onClick={() => shipMutation.mutate()}
              >
                {shipMutation.isPending ? "Creating…" : "Create shipment"}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}