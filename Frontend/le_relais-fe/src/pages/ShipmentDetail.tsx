import { useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  acceptShipment,
  cancelShipment,
  deliverShipment,
  failShipment,
  getShipment,
  pickupShipment,
  shipmentHistory,
} from "../api/shipments";
import { useAuth } from "../contexts/AuthContext";

const statusClass: Record<string, string> = {
  Pending:         "badge badge-warning",
  CarrierAssigned: "badge badge-info",
  PickedUp:        "badge badge-info",
  InTransit:       "badge badge-info",
  OutForDelivery:  "badge badge-info",
  Delivered:       "badge badge-success",
  Failed:          "badge badge-danger",
  Cancelled:       "badge badge-neutral",
};

export default function ShipmentDetail() {
  const { id } = useParams<{ id: string }>();
  const nav = useNavigate();
  const qc = useQueryClient();
  const { user } = useAuth();
  const [err, setErr] = useState<string | null>(null);
  const [showDeliverForm, setShowDeliverForm] = useState(false);
  const [proofName, setProofName] = useState("");
  const [proofNote, setProofNote] = useState("");

  const { data, isLoading, error } = useQuery({
    queryKey: ["shipment", id],
    queryFn: () => getShipment(id!),
    enabled: !!id,
  });
  const history = useQuery({
    queryKey: ["shipment-history", id],
    queryFn: () => shipmentHistory(id!),
    enabled: !!id,
  });

  const refresh = () => {
    qc.invalidateQueries({ queryKey: ["shipment", id] });
    qc.invalidateQueries({ queryKey: ["shipment-history", id] });
    qc.invalidateQueries({ queryKey: ["shipments-carrier"] });
    qc.invalidateQueries({ queryKey: ["shipments-selling"] });
  };

  const onErr = (e: any) =>
    setErr(e?.response?.data?.error ?? "Action failed.");

  const acceptMut = useMutation({ mutationFn: () => acceptShipment(id!), onSuccess: refresh, onError: onErr });
  const pickupMut = useMutation({ mutationFn: () => pickupShipment(id!), onSuccess: refresh, onError: onErr });
  const deliverMut = useMutation({
    mutationFn: () => deliverShipment(id!, proofName, proofNote || undefined),
    onSuccess: () => { refresh(); setShowDeliverForm(false); setProofName(""); setProofNote(""); },
    onError: onErr,
  });
  const failMut = useMutation({
    mutationFn: (reason: string) => failShipment(id!, reason),
    onSuccess: refresh, onError: onErr,
  });
  const cancelMut = useMutation({
    mutationFn: (reason: string) => cancelShipment(id!, reason),
    onSuccess: refresh, onError: onErr,
  });

  if (isLoading) return <div className="loading">Loading…</div>;
  if (error || !data) return <div className="page"><p className="error">Shipment not found.</p></div>;

  const isCarrier = data.carrierTenantId === user?.tenantId;
  const isSeller = data.tenantId === user?.tenantId;

  const canAccept = isCarrier && data.status === "Pending";
  const canPickup = isCarrier && data.status === "CarrierAssigned";
  const canDeliver = isCarrier && (data.status === "PickedUp" || data.status === "InTransit" || data.status === "OutForDelivery");
  const canFail = isCarrier && (data.status === "PickedUp" || data.status === "InTransit" || data.status === "OutForDelivery");
  const canCancel = isSeller && (data.status === "Pending" || data.status === "CarrierAssigned");

  return (
    <div className="page">
      <div className="order-header">
        <div>
          <button className="btn btn-ghost btn-sm" onClick={() => nav(-1)}>
            ← Back
          </button>
          <h2 style={{ marginTop: 8 }}>Shipment {data.shipmentNumber}</h2>
          <div className="muted small">
            {isSeller ? `via ${data.carrierName}` : `from ${data.sellerName}`} ·
            order {data.orderNumber}
          </div>
        </div>
        <span className={statusClass[data.status] ?? "badge badge-neutral"}>
          {data.status}
        </span>
      </div>

      <div className="order-grid">
        <div className="order-main">
          <div className="panel">
            <h3 className="panel-title">Route</h3>
            <div className="route-grid">
              <div>
                <div className="muted small">PICKUP</div>
                <div className="party-name">{data.pickupContactName}</div>
                <div className="muted small">{data.pickupContactPhone}</div>
                <div style={{ marginTop: 4 }}>{data.pickupAddress}</div>
              </div>
              <div>
                <div className="muted small">DELIVERY</div>
                <div className="party-name">{data.deliveryContactName}</div>
                <div className="muted small">{data.deliveryContactPhone}</div>
                <div style={{ marginTop: 4 }}>{data.deliveryAddress}</div>
              </div>
            </div>
            {data.notes && (
              <div style={{ marginTop: 16 }}>
                <div className="muted small">NOTES</div>
                <div>{data.notes}</div>
              </div>
            )}
          </div>

          {data.status === "Delivered" && data.proofOfDeliveryName && (
            <div className="panel">
              <h3 className="panel-title">Proof of delivery</h3>
              <div className="detail-row">
                <span className="muted">Received by</span>
                <span>{data.proofOfDeliveryName}</span>
              </div>
              {data.proofOfDeliveryNote && (
                <div className="detail-row">
                  <span className="muted">Note</span>
                  <span>{data.proofOfDeliveryNote}</span>
                </div>
              )}
              <div className="detail-row">
                <span className="muted">Delivered at</span>
                <span>
                  {data.deliveredAt
                    ? new Date(data.deliveredAt).toLocaleString()
                    : "—"}
                </span>
              </div>
              <p className="muted small" style={{ marginTop: 10 }}>
                Photo, GPS and signature capture are Phase 2. Name-based
                confirmation is used for the Jan 3 demo.
              </p>
            </div>
          )}

          <div className="panel">
            <h3 className="panel-title">Timeline</h3>
            <ol className="timeline">
              {history.data?.map((h) => (
                <li key={h.id} className="timeline-item">
                  <div className="timeline-dot" />
                  <div className="timeline-body">
                    <div className="timeline-status">
                      {h.fromStatus === h.toStatus
                        ? <strong>{h.toStatus}</strong>
                        : <>{h.fromStatus} → <strong>{h.toStatus}</strong></>}
                    </div>
                    <div className="muted small">
                      by {h.actorParty} ({h.changedByRole}) ·{" "}
                      {new Date(h.changedAt).toLocaleString()}
                    </div>
                    {h.reason && (
                      <div className="timeline-reason">"{h.reason}"</div>
                    )}
                  </div>
                </li>
              ))}
            </ol>
          </div>
        </div>

        <div className="order-side">
          <div className="panel">
            <h3 className="panel-title">Actions</h3>
            <div className="actions-stack">
              {canAccept && (
                <button
                  className="btn btn-primary"
                  onClick={() => acceptMut.mutate()}
                  disabled={acceptMut.isPending}
                >
                  Accept shipment
                </button>
              )}
              {canPickup && (
                <button
                  className="btn btn-primary"
                  onClick={() => pickupMut.mutate()}
                  disabled={pickupMut.isPending}
                >
                  Mark picked up
                </button>
              )}
              {canDeliver && !showDeliverForm && (
                <button
                  className="btn btn-primary"
                  onClick={() => setShowDeliverForm(true)}
                >
                  Mark delivered
                </button>
              )}
              {canFail && (
                <button
                  className="btn btn-outline-danger"
                  onClick={() => {
                    const reason = window.prompt("Reason for failure");
                    if (reason) failMut.mutate(reason);
                  }}
                >
                  Mark failed
                </button>
              )}
              {canCancel && (
                <button
                  className="btn btn-outline-danger"
                  onClick={() => {
                    const reason = window.prompt("Reason for cancellation");
                    if (reason) cancelMut.mutate(reason);
                  }}
                >
                  Cancel shipment
                </button>
              )}
              {!canAccept && !canPickup && !canDeliver && !canFail && !canCancel && (
                <p className="muted small">
                  {data.status === "Pending" && isSeller
                    ? "Waiting for the carrier to accept."
                    : data.status === "Delivered"
                    ? "This shipment is complete."
                    : "No actions available."}
                </p>
              )}
            </div>

            {showDeliverForm && (
              <div className="deliver-form">
                <label className="form-label">
                  Received by (recipient name)
                  <input
                    value={proofName}
                    onChange={(e) => setProofName(e.target.value)}
                    placeholder="e.g. Mrs. Chikowore"
                  />
                </label>
                <label className="form-label">
                  Note (optional)
                  <textarea
                    rows={2}
                    value={proofNote}
                    onChange={(e) => setProofNote(e.target.value)}
                    placeholder="Left with receptionist..."
                  />
                </label>
                <div className="simulate-buttons">
                  <button
                    className="btn btn-primary"
                    disabled={!proofName.trim() || deliverMut.isPending}
                    onClick={() => deliverMut.mutate()}
                  >
                    {deliverMut.isPending ? "Saving…" : "Confirm delivery"}
                  </button>
                  <button
                    className="btn btn-outline"
                    onClick={() => setShowDeliverForm(false)}
                  >
                    Cancel
                  </button>
                </div>
              </div>
            )}

            {err && <div className="error" style={{ marginTop: 12 }}>{err}</div>}
          </div>

          <div className="panel">
            <h3 className="panel-title">Details</h3>
            <div className="detail-row">
              <span className="muted">Order</span>
              <a onClick={() => nav(`/orders/${data.orderId}`)} className="link" style={{ cursor: "pointer" }}>
                {data.orderNumber}
              </a>
            </div>
            <div className="detail-row">
              <span className="muted">Seller</span>
              <span>{data.sellerName}</span>
            </div>
            <div className="detail-row">
              <span className="muted">Carrier</span>
              <span>{data.carrierName}</span>
            </div>
            <div className="detail-row">
              <span className="muted">Created</span>
              <span>{new Date(data.createdAt).toLocaleString()}</span>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}