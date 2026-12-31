import { useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { sellingOrders } from "../api/orders";
import OrderStatusBadge from "../components/OrderStatusBadge";

export default function Selling() {
  const { data, isLoading } = useQuery({
    queryKey: ["orders-selling"],
    queryFn: sellingOrders,
  });

  return (
    <div className="page">
      <h2>Orders received</h2>
      {isLoading && <p className="muted">Loading…</p>}
      {data && data.length === 0 && (
        <p className="muted">No orders yet.</p>
      )}
      {data && data.length > 0 && (
        <div className="list">
          {data.map((o) => (
            <Link to={`/orders/${o.id}`} key={o.id} className="list-row">
              <div className="list-primary">
                <div className="list-title">{o.orderNumber}</div>
                <div className="muted small">
                  from {o.counterpartyName} · {new Date(o.createdAt).toLocaleDateString()}
                </div>
              </div>
              <div className="list-meta">
                <OrderStatusBadge status={o.status} />
                <span className="list-total">
                  {o.currency} {o.total.toFixed(2)}
                </span>
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}