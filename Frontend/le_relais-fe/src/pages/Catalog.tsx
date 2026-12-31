import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { useNavigate } from "react-router-dom";
import { browseCatalog } from "../api/catalog";
import { useAuth } from "../contexts/AuthContext";

export default function Catalog() {
  const [search, setSearch] = useState("");
  const nav = useNavigate();
  const { user } = useAuth();

  const { data, isLoading } = useQuery({
    queryKey: ["catalog", search],
    queryFn: () => browseCatalog(search || undefined),
  });

  return (
    <div className="page">
      <h2>Catalog</h2>
      <input
        className="search"
        placeholder="Search products by name or SKU…"
        value={search}
        onChange={(e) => setSearch(e.target.value)}
      />
      {isLoading && <p className="muted">Loading…</p>}
      {data && data.length === 0 && (
        <p className="muted">No products match this search.</p>
      )}
      <div className="grid">
        {data?.map((item) => {
          const isOwnProduct = item.sellerTenantId === user?.tenantId;
          return (
            <div className="card" key={item.productId}>
              <div className="card-header">
                <strong>{item.name}</strong>
                <div className="muted small">{item.sku}</div>
              </div>
              <div className="card-row">
                <span className="price">
                  {item.currency} {item.unitPrice.toFixed(2)}
                </span>
                <span className="muted small">from {item.sellerName}</span>
              </div>
              <div className="card-row">
                <span className="pill">
                  {item.availableToPromise} available
                </span>
                {!isOwnProduct && item.availableToPromise > 0 && (
                  <button
                    className="btn btn-primary btn-sm"
                    onClick={() => nav(`/orders/new?productId=${item.productId}`)}
                  >
                    Order
                  </button>
                )}
                {isOwnProduct && (
                  <span className="muted small">Your product</span>
                )}
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}