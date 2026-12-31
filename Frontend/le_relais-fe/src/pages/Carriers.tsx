import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { addCarrier, listCarriers, removeCarrier } from "../api/carriers";

export default function Carriers() {
  const qc = useQueryClient();
  const [email, setEmail] = useState("");
  const [notes, setNotes] = useState("");
  const [err, setErr] = useState<string | null>(null);

  const { data, isLoading } = useQuery({
    queryKey: ["carriers"],
    queryFn: listCarriers,
  });

  const addMutation = useMutation({
    mutationFn: () => addCarrier(email.trim(), notes.trim() || undefined),
    onSuccess: () => {
      setEmail("");
      setNotes("");
      setErr(null);
      qc.invalidateQueries({ queryKey: ["carriers"] });
    },
    onError: (e: any) =>
      setErr(e?.response?.data?.error ?? "Could not add carrier."),
  });

  const removeMutation = useMutation({
    mutationFn: (id: string) => removeCarrier(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: ["carriers"] }),
  });

  return (
    <div className="page">
      <h2>My carriers</h2>
      <p className="muted small" style={{ marginTop: -12, marginBottom: 20 }}>
        Add a carrier by email before assigning shipments to them. The carrier
        must have a Le Relais account with the Carrier capability.
      </p>

      <div className="panel">
        <h3 className="panel-title">Add a carrier</h3>
        <label className="form-label">
          Carrier account email
          <input
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            placeholder="courier@swift.co.zw"
            type="email"
          />
        </label>
        <label className="form-label">
          Notes (optional)
          <input
            value={notes}
            onChange={(e) => setNotes(e.target.value)}
            placeholder="Preferred for Harare–Bulawayo runs"
          />
        </label>
        {err && <div className="error" style={{ marginBottom: 12 }}>{err}</div>}
        <button
          className="btn btn-primary"
          onClick={() => addMutation.mutate()}
          disabled={addMutation.isPending || !email.trim()}
        >
          {addMutation.isPending ? "Adding…" : "Add carrier"}
        </button>
      </div>

      <div className="panel">
        <h3 className="panel-title">Carriers</h3>
        {isLoading && <p className="muted">Loading…</p>}
        {data && data.length === 0 && (
          <p className="muted small">No carriers added yet.</p>
        )}
        {data && data.length > 0 && (
          <div className="list">
            {data.map((c) => (
              <div className="list-row list-row-static" key={c.id}>
                <div className="list-primary">
                  <div className="list-title">{c.carrierName}</div>
                  <div className="muted small">
                    Added {new Date(c.createdAt).toLocaleDateString()}
                  </div>
                </div>
                <div className="list-meta">
                  <span className="badge badge-success">{c.status}</span>
                  <button
                    className="btn btn-ghost btn-sm"
                    onClick={() => removeMutation.mutate(c.id)}
                  >
                    Remove
                  </button>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}