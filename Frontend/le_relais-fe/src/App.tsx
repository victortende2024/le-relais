import type{ ReactNode } from "react";
import { BrowserRouter, Routes, Route, Navigate } from "react-router-dom";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { AuthProvider, useAuth } from "./contexts/AuthContext";
import Sidebar from "./components/Sidebar";
import Login from "./pages/Login";
import Register from "./pages/Register";
import Catalog from "./pages/Catalog";
import Orders from "./pages/Orders";
import Selling from "./pages/Selling";
import OrderNew from "./pages/OrderNew";
import OrderDetail from "./pages/OrderDetail";
import Invoices from "./pages/Invoices";
import InvoiceDetail from "./pages/InvoiceDetail";
import Carriers from "./pages/Carriers";
import Deliveries from "./pages/Deliveries";
import ShipmentDetail from "./pages/ShipmentDetail";
import Dashboard from "./pages/Dashboard";
import "./index.css";

const qc = new QueryClient();

function Protected({ children }: { children: ReactNode }) {
  const { user, loading } = useAuth();
  if (loading) return <div className="loading">Loading…</div>;
  if (!user) return <Navigate to="/login" replace />;
  return <>{children}</>;
}

function AppShell({ children }: { children: ReactNode }) {
  const { user, logout } = useAuth();
  return (
    <div className="app-shell">
      <Sidebar />
      <div className="app-main">
        <header className="topbar">
          <div className="topbar-left">
            <span className="topbar-tenant">{user?.tenantName}</span>
          </div>
          <div className="topbar-right">
            <button className="topbar-logout" onClick={logout}>
              Sign out
            </button>
          </div>
        </header>
        <main className="content">{children}</main>
      </div>
    </div>
  );
}

function Page({ children }: { children: ReactNode }) {
  return (
    <Protected>
      <AppShell>{children}</AppShell>
    </Protected>
  );
}

export default function App() {
  return (
    <QueryClientProvider client={qc}>
      <BrowserRouter>
        <AuthProvider>
          <Routes>
            <Route path="/login" element={<Login />} />
            <Route path="/register" element={<Register />} />
            <Route path="/" element={<Page><Dashboard /></Page>} />
            <Route path="/catalog" element={<Page><Catalog /></Page>} />
            <Route path="/orders" element={<Page><Orders /></Page>} />
            <Route path="/orders/new" element={<Page><OrderNew /></Page>} />
            <Route path="/orders/:id" element={<Page><OrderDetail /></Page>} />
            <Route path="/sell" element={<Page><Selling /></Page>} />
            <Route path="*" element={<Navigate to="/" replace />} />
            <Route path="/invoices" element={<Page><Invoices /></Page>} />
            <Route path="/invoices/:id" element={<Page><InvoiceDetail /></Page>} />
            <Route path="/carriers" element={<Page><Carriers /></Page>} />
            <Route path="/deliveries" element={<Page><Deliveries /></Page>} />
            <Route path="/shipments/:id" element={<Page><ShipmentDetail /></Page>} />
          </Routes>
        </AuthProvider>
      </BrowserRouter>
    </QueryClientProvider>
  );
}