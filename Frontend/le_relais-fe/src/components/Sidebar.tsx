import { NavLink } from "react-router-dom";
import { useAuth } from "../contexts/AuthContext";

const navItems = [
  { to: "/", label: "Dashboard", end: true },
  { to: "/catalog", label: "Catalog", end: false },
  { to: "/orders", label: "Orders", end: false },
  { to: "/sell", label: "Selling", end: false },
  { to: "/invoices", label: "Invoices", end: false },
  { to: "/carriers", label: "Carriers", end: false },
  { to: "/deliveries", label: "Deliveries", end: false },
];

export default function Sidebar() {
  const { user, logout } = useAuth();
  if (!user) return null;

  return (
    <aside className="sidebar">
      <div className="sidebar-header">
        <NavLink to="/" className="sidebar-brand">
          Le Relais
        </NavLink>
        <span className="sidebar-tag">B2B trade & deliver</span>
      </div>

      <nav className="sidebar-nav">
        {navItems.map((item) => (
          <NavLink
            key={item.to}
            to={item.to}
            end={item.end}
            className={({ isActive }) =>
              "sidebar-link" + (isActive ? " sidebar-link-active" : "")
            }
          >
            {item.label}
          </NavLink>
        ))}
      </nav>

      <div className="sidebar-footer">
        <div className="sidebar-user">
          <div className="sidebar-avatar">
            {user.fullName.charAt(0).toUpperCase()}
          </div>
          <div className="sidebar-user-info">
            <span className="sidebar-user-name">{user.fullName}</span>
            <span className="sidebar-user-email">{user.email}</span>
          </div>
        </div>
        <button className="sidebar-logout" onClick={logout}>
          Sign out
        </button>
      </div>
    </aside>
  );
}