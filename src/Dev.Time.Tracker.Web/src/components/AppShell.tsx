import { useEffect, useState, type ReactNode } from "react";
import { NavLink, useLocation } from "react-router-dom";
import { InstallButton } from "./InstallButton";
import { OfflineBadge } from "./OfflineBadge";
import { ThemeToggle } from "./ThemeToggle";

const LINKS = [
  { to: "/", end: true, label: "Cálculo", hint: "Horas e ranking" },
  { to: "/dashboard", end: false, label: "Reino", hint: "Dashboard" },
  { to: "/hero", end: false, label: "Herói", hint: "Ficha" },
  { to: "/party", end: false, label: "Party", hint: "Squad" }
] as const;

export function AppShell({ children }: { children: ReactNode }) {
  const [open, setOpen] = useState(false);
  const location = useLocation();

  useEffect(() => {
    setOpen(false);
  }, [location.pathname]);

  useEffect(() => {
    document.body.style.overflow = open ? "hidden" : "";
    return () => {
      document.body.style.overflow = "";
    };
  }, [open]);

  return (
    <div className="shell">
      {open && (
        <button type="button" className="rail-backdrop" aria-label="Fechar menu" onClick={() => setOpen(false)} />
      )}
      <aside id="rail" className={`rail${open ? " is-open" : ""}`} aria-label="Navegação do reino">
        <div className="rail-brand">
          <p className="kicker">MMORPG de carreira</p>
          <strong>Dev Tracker</strong>
        </div>
        <nav className="rail-nav">
          {LINKS.map((link) => (
            <NavLink key={link.to} to={link.to} end={link.end} className="rail-link">
              <span className="rail-link-label">{link.label}</span>
              <span className="rail-link-hint">{link.hint}</span>
            </NavLink>
          ))}
        </nav>
        <div className="rail-foot">
          <OfflineBadge />
          <InstallButton />
          <ThemeToggle />
        </div>
      </aside>
      <div className="stage">
        <div className="stage-bar">
          <button type="button" className="menu-btn" aria-expanded={open} aria-controls="rail" onClick={() => setOpen((v) => !v)}>
            Menu
          </button>
          <span className="stage-bar-title">Dev Tracker</span>
        </div>
        {children}
      </div>
      <nav className="dock" aria-label="Atalhos">
        {LINKS.map((link) => (
          <NavLink key={link.to} to={link.to} end={link.end}>
            {link.label}
          </NavLink>
        ))}
      </nav>
    </div>
  );
}
