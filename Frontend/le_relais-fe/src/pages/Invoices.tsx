import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { issuedInvoices, receivedInvoices } from "../api/invoices";

type View = "issued" | "received";

export default function Invoices() {
  const [view, setView] = useState<View>("issued");

  const issued = useQuery({
    queryKey: ["invoices-issued"],
    queryFn: issuedInvoices,
    enabled: view === "issued",
  });
  const received = useQuery({
    queryKey: ["invoices-received"],
    queryFn: receivedInvoices,
    enabled: view === "received",
  });

  const data = view === "issued" ? issued.data : received.data;
  const isLoading = view === "issued" ? issued.isLoading : received.isLoading;

  return (
    <div className="page">
      <h2>Invoices</h2>

      <div className="tabs">
        <button
          className={"tab" + (view === "issued" ? " tab-active" : "")}
          onClick={() => setView("issued")}
        >
          Issued (to buyers)
        </button>
        <button
          className={"tab" + (view === "received" ? " tab-active" : "")}
          onClick={() => setView("received")}
        >
          Received (from sellers)
        </button>
      </div>

      {isLoading && <p className="muted">Loading…</p>}
      {data && data.length === 0 && (
        <p className="muted">
          {view === "issued"
            ? "No invoices issued yet. Confirm an order to issue one."
            : "No invoices received yet."}
        </p>
      )}
      {data && data.length > 0 && (
        <div className="list">
          {data.map((inv) => (
            <Link to={`/invoices/${inv.id}`} key={inv.id} className="list-row">
              <div className="list-primary">
                <div className="list-title">{inv.invoiceNumber}</div>
                <div className="muted small">
                  {view === "issued" ? "to" : "from"} {inv.counterpartyName} ·{" "}
                  {new Date(inv.issueDate).toLocaleDateString()}
                </div>
              </div>
              <div className="list-meta">
                <span className={`badge badge-invoice-${inv.status.toLowerCase()}`}>
                  {inv.status}
                </span>
                <span className="list-total">
                  {inv.currency} {inv.total.toFixed(2)}
                </span>
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}