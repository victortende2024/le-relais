import { useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { buyingOrders } from "../api/orders";
import OrderStatusBadge from "../components/OrderStatusBadge";

export default function Orders() {
  const { data, isLoading } = useQuery({
    queryKey: ["orders-buying"],
    queryFn: buyingOrders,
  });

  return (
    <div className="page">
      <h2>Orders placed</h2>
      {isLoading && <p className="muted">Loading…</p>}
      {data && data.length === 0 && (
        <p className="muted">
          You haven't placed any orders yet. Visit the{" "}
          <Link to="/" className="link">Catalog</Link> to start.
        </p>
      )}
      {data && data.length > 0 && (
        <div className="list">
          {data.map((o) => (
            <Link to={`/orders/${o.id}`} key={o.id} className="list-row">
              <div className="list-primary">
                <div className="list-title">{o.orderNumber}</div>
                <div className="muted small">
                  {o.counterpartyName} · {new Date(o.createdAt).toLocaleDateString()}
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