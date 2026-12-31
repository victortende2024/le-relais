import { useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import {
  fetchDashboard,

} from "../api/dashboard";
import type { SellerDashboard, BuyerDashboard, CarrierDashboard } from "../api/dashboard";
import { useAuth } from "../contexts/AuthContext";
import OrderStatusBadge from "../components/OrderStatusBadge";

function Kpi({ label, value }: { label: string; value: string | number }) {
  return (
    <div className="kpi">
      <div className="kpi-label">{label}</div>
      <div className="kpi-value">{value}</div>
    </div>
  );
}

function money(currency: string, amount: number) {
  return `${currency} ${amount.toLocaleString(undefined, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  })}`;
}

export default function Dashboard() {
  const { user } = useAuth();
  const { data, isLoading, error } = useQuery({
    queryKey: ["dashboard"],
    queryFn: fetchDashboard,
  });

  if (isLoading) return <div className="loading">Loading dashboard…</div>;
  if (error || !data)
    return <div className="page"><p className="error">Could not load dashboard.</p></div>;

  const firstName = user?.fullName?.split(" ")[0] ?? "there";

  return (
    <div className="page">
      <h2>Welcome back, {firstName}</h2>
      <p className="muted small" style={{ marginTop: -12, marginBottom: 28 }}>
        {user?.tenantName} ·{" "}
        {new Date().toLocaleDateString(undefined, {
          weekday: "long", year: "numeric", month: "long", day: "numeric",
        })}
      </p>

      {data.seller && <SellerSection data={data.seller} />}
      {data.buyer && <BuyerSection data={data.buyer} />}
      {data.carrier && <CarrierSection data={data.carrier} />}
    </div>
  );
}

function SellerSection({ data }: { data: SellerDashboard }) {
  return (
    <section className="dash-section">
      <h3 className="dash-heading">Selling</h3>
      <div className="kpi-grid">
        <Kpi label="Awaiting confirmation" value={data.ordersAwaitingConfirmation} />
        <Kpi label="In progress" value={data.ordersInProgress} />
        <Kpi label="Fulfilled this month" value={data.ordersFulfilledThisMonth} />
        <Kpi label="Revenue this month" value={money(data.baseCurrency, data.revenueThisMonth)} />
        <Kpi label="Unpaid invoices" value={data.unpaidInvoices} />
        <Kpi label="Outstanding" value={money(data.baseCurrency, data.outstandingAmount)} />
      </div>

      {data.pendingConfirmation.length > 0 && (
        <div className="panel">
          <h4 className="panel-title">Needs your confirmation</h4>
          <div className="list">
            {data.pendingConfirmation.map((o) => (
              <Link to={`/orders/${o.id}`} key={o.id} className="list-row">
                <div className="list-primary">
                  <div className="list-title">{o.orderNumber}</div>
                  <div className="muted small">from {o.counterpartyName}</div>
                </div>
                <div className="list-meta">
                  <OrderStatusBadge status={o.status} />
                  <span className="list-total">{o.currency} {o.total.toFixed(2)}</span>
                </div>
              </Link>
            ))}
          </div>
        </div>
      )}

      {data.unpaidInvoicesList.length > 0 && (
        <div className="panel">
          <h4 className="panel-title">Unpaid invoices</h4>
          <div className="list">
            {data.unpaidInvoicesList.map((inv) => (
              <Link to={`/invoices/${inv.id}`} key={inv.id} className="list-row">
                <div className="list-primary">
                  <div className="list-title">{inv.invoiceNumber}</div>
                  <div className="muted small">to {inv.counterpartyName}</div>
                </div>
                <div className="list-meta">
                  <span className={`badge badge-invoice-${inv.status.toLowerCase()}`}>{inv.status}</span>
                  <span className="list-total">{inv.currency} {inv.total.toFixed(2)}</span>
                </div>
              </Link>
            ))}
          </div>
        </div>
      )}

      {data.recentOrders.length > 0 && (
        <div className="panel">
          <h4 className="panel-title">Recent orders</h4>
          <div className="list">
            {data.recentOrders.map((o) => (
              <Link to={`/orders/${o.id}`} key={o.id} className="list-row">
                <div className="list-primary">
                  <div className="list-title">{o.orderNumber}</div>
                  <div className="muted small">from {o.counterpartyName}</div>
                </div>
                <div className="list-meta">
                  <OrderStatusBadge status={o.status} />
                  <span className="list-total">{o.currency} {o.total.toFixed(2)}</span>
                </div>
              </Link>
            ))}
          </div>
        </div>
      )}

      {data.recentOrders.length === 0 && data.ordersAwaitingConfirmation === 0 && (
        <div className="panel">
          <p className="muted small" style={{ margin: 0 }}>
            No selling activity yet. Buyers who order from your catalog will appear here.
          </p>
        </div>
      )}
    </section>
  );
}

function BuyerSection({ data }: { data: BuyerDashboard }) {
  return (
    <section className="dash-section">
      <h3 className="dash-heading">Buying</h3>
      <div className="kpi-grid">
        <Kpi label="Drafts" value={data.draftOrders} />
        <Kpi label="Awaiting seller" value={data.ordersAwaitingConfirmation} />
        <Kpi label="Awaiting delivery" value={data.ordersAwaitingDelivery} />
        <Kpi label="Fulfilled this month" value={data.ordersFulfilledThisMonth} />
        <Kpi label="Spend this month" value={money(data.baseCurrency, data.spendThisMonth)} />
        <Kpi label="Invoices due" value={money(data.baseCurrency, data.amountDue)} />
      </div>

      {data.draftOrdersList.length > 0 && (
        <div className="panel">
          <h4 className="panel-title">Draft orders</h4>
          <div className="list">
            {data.draftOrdersList.map((o) => (
              <Link to={`/orders/${o.id}`} key={o.id} className="list-row">
                <div className="list-primary">
                  <div className="list-title">{o.orderNumber}</div>
                  <div className="muted small">from {o.counterpartyName}</div>
                </div>
                <div className="list-meta">
                  <OrderStatusBadge status={o.status} />
                  <span className="list-total">{o.currency} {o.total.toFixed(2)}</span>
                </div>
              </Link>
            ))}
          </div>
        </div>
      )}

      {data.invoicesAwaitingPaymentList.length > 0 && (
        <div className="panel">
          <h4 className="panel-title">Invoices awaiting payment</h4>
          <div className="list">
            {data.invoicesAwaitingPaymentList.map((inv) => (
              <Link to={`/invoices/${inv.id}`} key={inv.id} className="list-row">
                <div className="list-primary">
                  <div className="list-title">{inv.invoiceNumber}</div>
                  <div className="muted small">from {inv.counterpartyName}</div>
                </div>
                <div className="list-meta">
                  <span className={`badge badge-invoice-${inv.status.toLowerCase()}`}>{inv.status}</span>
                  <span className="list-total">{inv.currency} {inv.total.toFixed(2)}</span>
                </div>
              </Link>
            ))}
          </div>
        </div>
      )}

      {data.recentOrders.length > 0 && (
        <div className="panel">
          <h4 className="panel-title">Recent orders</h4>
          <div className="list">
            {data.recentOrders.map((o) => (
              <Link to={`/orders/${o.id}`} key={o.id} className="list-row">
                <div className="list-primary">
                  <div className="list-title">{o.orderNumber}</div>
                  <div className="muted small">from {o.counterpartyName}</div>
                </div>
                <div className="list-meta">
                  <OrderStatusBadge status={o.status} />
                  <span className="list-total">{o.currency} {o.total.toFixed(2)}</span>
                </div>
              </Link>
            ))}
          </div>
        </div>
      )}

      {data.recentOrders.length === 0 && data.draftOrders === 0 && (
        <div className="panel">
          <p className="muted small" style={{ margin: 0 }}>
            No buying activity yet. Browse the <Link to="/catalog" className="link">catalog</Link> to place your first order.
          </p>
        </div>
      )}
    </section>
  );
}

function CarrierSection({ data }: { data: CarrierDashboard }) {
  return (
    <section className="dash-section">
      <h3 className="dash-heading">Deliveries</h3>
      <div className="kpi-grid">
        <Kpi label="Pending acceptance" value={data.shipmentsPendingAcceptance} />
        <Kpi label="In flight" value={data.shipmentsInFlight} />
        <Kpi label="Delivered this month" value={data.shipmentsDeliveredThisMonth} />
      </div>

      {data.pendingShipments.length > 0 && (
        <div className="panel">
          <h4 className="panel-title">Awaiting your acceptance</h4>
          <div className="list">
            {data.pendingShipments.map((s) => (
              <Link to={`/shipments/${s.id}`} key={s.id} className="list-row">
                <div className="list-primary">
                  <div className="list-title">{s.shipmentNumber}</div>
                  <div className="muted small">
                    to {s.deliveryContactName} — {s.deliveryAddress}
                  </div>
                </div>
                <div className="list-meta">
                  <span className="badge badge-warning">{s.status}</span>
                </div>
              </Link>
            ))}
          </div>
        </div>
      )}

      {data.activeShipments.length > 0 && (
        <div className="panel">
          <h4 className="panel-title">Active shipments</h4>
          <div className="list">
            {data.activeShipments.map((s) => (
              <Link to={`/shipments/${s.id}`} key={s.id} className="list-row">
                <div className="list-primary">
                  <div className="list-title">{s.shipmentNumber}</div>
                  <div className="muted small">
                    to {s.deliveryContactName} — {s.deliveryAddress}
                  </div>
                </div>
                <div className="list-meta">
                  <span className="badge badge-info">{s.status}</span>
                </div>
              </Link>
            ))}
          </div>
        </div>
      )}

      {data.pendingShipments.length === 0 && data.activeShipments.length === 0 && (
        <div className="panel">
          <p className="muted small" style={{ margin: 0 }}>
            No shipments assigned to you yet.
          </p>
        </div>
      )}
    </section>
  );
}