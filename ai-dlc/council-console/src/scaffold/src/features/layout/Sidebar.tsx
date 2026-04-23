import { NavLink } from "react-router-dom";
import Icon from "../icons/Icon";
import { cx } from "@/lib/utils/cx";

const NAV = [
  { to: "/dashboard", label: "Dashboard", icon: "home" as const },
  { to: "/new",       label: "New Run",   icon: "sparkle" as const },
  { to: "/runs",      label: "Active Runs", icon: "activity" as const, badge: 2 },
  { to: "/history",   label: "History",   icon: "history" as const },
  { to: "/models",    label: "Council Models", icon: "grid" as const },
  { to: "/agents",    label: "Agents",    icon: "users" as const },
  { to: "/artifacts", label: "Artifacts", icon: "file" as const },
  { to: "/telegram",  label: "Telegram",  icon: "send" as const },
  { to: "/settings",  label: "Settings",  icon: "settings" as const }
];

export default function Sidebar({ pathname }: { pathname: string }) {
  return (
    <aside className="sidebar">
      <div className="sidebar-brand">
        <div className="brand-mark">
          <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8">
            <circle cx="8" cy="8" r="3"/><circle cx="16" cy="8" r="3"/>
            <circle cx="8" cy="16" r="3"/><circle cx="16" cy="16" r="3"/>
            <path d="M10.5 9.5 13.5 9.5M9.5 10.5 9.5 13.5M14.5 10.5 14.5 13.5M10.5 14.5 13.5 14.5"/>
          </svg>
        </div>
        <div>
          <div className="brand-title">Council</div>
          <div className="brand-sub mono">v2.4.0</div>
        </div>
      </div>

      <NavLink to="/new" className="new-run-btn">
        <Icon name="plus" size={14}/> New Run
        <span className="kbd">⌘N</span>
      </NavLink>

      <nav className="sidenav">
        {NAV.map(item => {
          const active = pathname === item.to || (item.to === "/runs" && pathname.startsWith("/runs"));
          return (
            <NavLink key={item.to} to={item.to} className={cx("sidenav-item", active && "active")}>
              <Icon name={item.icon} size={15}/>
              <span>{item.label}</span>
              {item.badge && <span className="count-badge" style={{ marginLeft: "auto" }}>{item.badge}</span>}
            </NavLink>
          );
        })}
      </nav>

      <div className="sidebar-foot">
        <div className="workspace-chip">
          <span className="workspace-dot"/>
          <div>
            <div className="ws-name">Acme · prod</div>
            <div className="ws-sub">12 runs</div>
          </div>
        </div>
      </div>
    </aside>
  );
}
