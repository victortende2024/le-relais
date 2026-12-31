import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { register } from "../api/auth";

export default function Register() {
  const [form, setForm] = useState({
    email: "",
    password: "",
    fullName: "",
    companyName: "",
    companySlug: "",
    capabilities: 3,
    countryCode: "ZW",
    baseCurrency: "USD",
  });
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const nav = useNavigate();

  const upd = (k: string, v: any) => setForm({ ...form, [k]: v });

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await register(form);
      nav("/login");
    } catch (err: any) {
      setError(err?.response?.data?.error ?? "Registration failed");
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="auth-shell">
      <form className="auth-card" onSubmit={submit}>
        <h1>Register your business</h1>
        <label>Email
          <input value={form.email} onChange={(e) => upd("email", e.target.value)} type="email" required />
        </label>
        <label>Password
          <input value={form.password} onChange={(e) => upd("password", e.target.value)} type="password" required minLength={8} />
        </label>
        <label>Full name
          <input value={form.fullName} onChange={(e) => upd("fullName", e.target.value)} required />
        </label>
        <label>Company name
          <input value={form.companyName} onChange={(e) => upd("companyName", e.target.value)} required />
        </label>
        <label>Company slug (URL-safe, e.g. acme-wholesale)
          <input value={form.companySlug} onChange={(e) => upd("companySlug", e.target.value)} required pattern="[a-z0-9-]+" />
        </label>
        <label>Capabilities (1=Seller, 2=Buyer, 3=Both)
          <select value={form.capabilities} onChange={(e) => upd("capabilities", Number(e.target.value))}>
            <option value={1}>Seller</option>
            <option value={2}>Buyer</option>
            <option value={3}>Seller & Buyer</option>
          </select>
        </label>
        {error && <div className="error">{error}</div>}
        <button disabled={busy} type="submit">{busy ? "Creating…" : "Create account"}</button>
        <p className="muted small">Already have an account? <Link to="/login">Sign in</Link></p>
      </form>
    </div>
  );
}