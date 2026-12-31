import { useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { carrierShipments } from "../api/shipments";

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

export default function Deliveries() {
  const { data, isLoading } = useQuery({
    queryKey: ["shipments-carrier"],
    queryFn: carrierShipments,
  });

  return (
    <div className="page">
      <h2>Deliveries</h2>
      <p className="muted small" style={{ marginTop: -12, marginBottom: 20 }}>
        Shipments assigned to your carrier business.
      </p>

      {isLoading && <p className="muted">Loading…</p>}
      {data && data.length === 0 && (
        <p className="muted small">No deliveries assigned yet.</p>
      )}
      {data && data.length > 0 && (
        <div className="list">
          {data.map((s) => (
            <Link to={`/shipments/${s.id}`} key={s.id} className="list-row">
              <div className="list-primary">
                <div className="list-title">{s.shipmentNumber}</div>
                <div className="muted small">
                  To {s.deliveryContactName} — {s.deliveryAddress}
                </div>
              </div>
              <div className="list-meta">
                <span className={statusClass[s.status] ?? "badge badge-neutral"}>
                  {s.status}
                </span>
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}