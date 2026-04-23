import { useEffect, useState } from "react";
import { Routes, Route, Navigate, useNavigate, useLocation } from "react-router-dom";
import Sidebar from "./features/layout/Sidebar";
import Topbar from "./features/layout/Topbar";
import Dashboard from "./screens/Dashboard";
import NewRun from "./screens/NewRun";
import Runs from "./screens/Runs";
import RunLive from "./screens/RunLive";
import History from "./screens/History";
import Models from "./screens/Models";
import Agents from "./screens/Agents";
import Artifacts from "./screens/Artifacts";
import Telegram from "./screens/Telegram";
import Settings from "./screens/Settings";

export default function App() {
  const nav = useNavigate();
  const loc = useLocation();
  const [tweaksOpen, setTweaksOpen] = useState(false);

  useEffect(() => {
    const onMsg = (e: MessageEvent) => {
      const d = e.data as { type?: string };
      if (d?.type === "__activate_edit_mode") setTweaksOpen(true);
      if (d?.type === "__deactivate_edit_mode") setTweaksOpen(false);
    };
    window.addEventListener("message", onMsg);
    window.parent.postMessage({ type: "__edit_mode_available" }, "*");
    return () => window.removeEventListener("message", onMsg);
  }, []);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if ((e.metaKey || e.ctrlKey) && e.key === "n") { e.preventDefault(); nav("/new"); }
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [nav]);

  return (
    <div className="shell">
      <Sidebar pathname={loc.pathname} />
      <div className="main">
        <Topbar tweaksOpen={tweaksOpen} setTweaksOpen={setTweaksOpen} />
        <div className="main-scroll">
          <Routes>
            <Route path="/" element={<Navigate to="/dashboard" replace />} />
            <Route path="/dashboard" element={<Dashboard />} />
            <Route path="/new" element={<NewRun />} />
            <Route path="/runs" element={<Runs />} />
            <Route path="/runs/:id" element={<RunLive />} />
            <Route path="/history" element={<History />} />
            <Route path="/models" element={<Models />} />
            <Route path="/agents" element={<Agents />} />
            <Route path="/artifacts" element={<Artifacts />} />
            <Route path="/telegram" element={<Telegram />} />
            <Route path="/settings" element={<Settings />} />
          </Routes>
        </div>
      </div>
    </div>
  );
}
