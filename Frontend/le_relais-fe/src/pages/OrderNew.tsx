import { useEffect, useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import { useMutation, useQuery } from "@tanstack/react-query";
import { browseCatalog } from "../api/catalog";
import { createOrder, placeOrder } from "../api/orders";

type LineState = { productId: string; quantity: number };

export default function OrderNew() {
  const [params] = useSearchParams();
  const initialProductId = params.get("productId") ?? "";
  const nav = useNavigate();

  const catalogQuery = useQuery({
    queryKey: ["catalog"],
    queryFn: () => browseCatalog(),
  });

  const [lines, setLines] = useState<LineState[]>([]);
  const [poNumber, setPoNumber] = useState("");
  const [notes, setNotes] = useState("");
  const [addProductId, setAddProductId] = useState("");
  const [error, setError] = useState<string | null>(null);

  // Seed the first line from the query param once catalog loads.
  useEffect(() => {
    if (!initialProductId || !catalogQuery.data || lines.length > 0) return;
    const p = catalogQuery.data.find((x) => x.productId === initialProductId);
    if (p) setLines([{ productId: p.productId, quantity: 1 }]);
  }, [initialProductId, catalogQuery.data, lines.length]);

  const initialProduct = catalogQuery.data?.find(
    (p) => p.productId === initialProductId
  );
  const sellerTenantId = initialProduct?.sellerTenantId;
  const sellerName = initialProduct?.sellerName;

  const sellerProducts =
    catalogQuery.data?.filter((p) => p.sellerTenantId === sellerTenantId) ?? [];
  const productsAvailableToAdd = sellerProducts.filter(
    (p) => !lines.some((l) => l.productId === p.productId) && p.availableToPromise > 0
  );

  const createDraftMutation = useMutation({
    mutationFn: () =>
      createOrder({
        sellerTenantId: sellerTenantId!,
        lines,
        purchaseOrderNumber: poNumber.trim() || undefined,
        notes: notes.trim() || undefined,
      }),
  });

  const submit = async (placeImmediately: boolean) => {
    setError(null);
    if (!sellerTenantId) return setError("No product selected.");
    if (lines.length === 0) return setError("Add at least one line.");
    if (lines.some((l) => l.quantity <= 0)) return setError("Quantities must be positive.");

    try {
      const { orderId } = await createDraftMutation.mutateAsync();
      if (placeImmediately) {
        await placeOrder(orderId);
      }
      nav(`/orders/${orderId}`);
    } catch (err: any) {
      setError(err?.response?.data?.error ?? "Could not create order.");
    }
  };

  if (catalogQuery.isLoading) return <div className="loading">Loading…</div>;
  if (!initialProduct) {
    return (
      <div className="page">
        <h2>New order</h2>
        <p className="error">No product selected. Start from the catalog.</p>
      </div>
    );
  }

  const estimatedTotal = lines.reduce((sum, line) => {
    const p = catalogQuery.data?.find((x) => x.productId === line.productId);
    return sum + (p ? p.unitPrice * line.quantity : 0);
  }, 0);

  return (
    <div className="page">
      <h2>New order</h2>
      <p className="muted small" style={{ marginTop: -12, marginBottom: 20 }}>
        Ordering from <strong>{sellerName}</strong>
      </p>

      <div className="panel">
        <h3 className="panel-title">Lines</h3>
        <div className="order-lines">
          {lines.map((line) => {
            const p = catalogQuery.data?.find((x) => x.productId === line.productId);
            if (!p) return null;
            return (
              <div className="line-row" key={line.productId}>
                <div className="line-info">
                  <strong>{p.name}</strong>
                  <div className="muted small">{p.sku}</div>
                </div>
                <div className="line-meta">
                  <span className="muted small">
                    {p.currency} {p.unitPrice.toFixed(2)} · ATP {p.availableToPromise}
                  </span>
                </div>
                <input
                  className="qty-input"
                  type="number"
                  min={1}
                  max={p.availableToPromise}
                  value={line.quantity}
                  onChange={(e) =>
                    setLines((prev) =>
                      prev.map((x) =>
                        x.productId === line.productId
                          ? { ...x, quantity: Number(e.target.value) || 1 }
                          : x
                      )
                    )
                  }
                />
                <button
                  className="btn btn-ghost"
                  onClick={() =>
                    setLines((prev) => prev.filter((x) => x.productId !== line.productId))
                  }
                >
                  Remove
                </button>
              </div>
            );
          })}
        </div>

        {productsAvailableToAdd.length > 0 && (
          <div className="add-line">
            <select
              value={addProductId}
              onChange={(e) => setAddProductId(e.target.value)}
            >
              <option value="">Add product from same seller…</option>
              {productsAvailableToAdd.map((p) => (
                <option key={p.productId} value={p.productId}>
                  {p.name} — {p.currency} {p.unitPrice.toFixed(2)} (ATP {p.availableToPromise})
                </option>
              ))}
            </select>
            <button
              className="btn btn-outline btn-sm"
              disabled={!addProductId}
              onClick={() => {
                if (!addProductId) return;
                setLines((prev) => [...prev, { productId: addProductId, quantity: 1 }]);
                setAddProductId("");
              }}
            >
              Add line
            </button>
          </div>
        )}
      </div>

      <div className="panel">
        <h3 className="panel-title">Details</h3>
        <label className="form-label">
          Purchase order number (optional)
          <input
            value={poNumber}
            onChange={(e) => setPoNumber(e.target.value)}
            placeholder="PO-2026-001"
          />
        </label>
        <label className="form-label">
          Notes (optional)
          <textarea
            value={notes}
            onChange={(e) => setNotes(e.target.value)}
            rows={3}
            placeholder="Delivery instructions, contact person, etc."
          />
        </label>
      </div>

      <div className="order-summary">
        <div>
          <span className="muted">Total</span>
          <div className="total-value">
            {initialProduct.currency} {estimatedTotal.toFixed(2)}
          </div>
        </div>
        <div className="order-summary-actions">
          <button
            className="btn btn-outline"
            onClick={() => submit(false)}
            disabled={createDraftMutation.isPending}
          >
            Save as draft
          </button>
          <button
            className="btn btn-primary"
            onClick={() => submit(true)}
            disabled={createDraftMutation.isPending}
          >
            {createDraftMutation.isPending ? "Placing…" : "Place order"}
          </button>
        </div>
      </div>

      {error && <div className="error" style={{ marginTop: 12 }}>{error}</div>}
    </div>
  );
}