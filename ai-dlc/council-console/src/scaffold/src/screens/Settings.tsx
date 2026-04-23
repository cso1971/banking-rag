import { useState, type ReactNode } from "react";
import Icon from "@/features/icons/Icon";
import { useModels } from "@/lib/hooks/useCatalog";

export default function Settings() {
  const models = useModels() ?? [];
  return (
    <div className="page page-narrow">
      <div className="page-head">
        <div>
          <div className="eyebrow mono">Workspace</div>
          <h1 className="page-title">Settings</h1>
          <p className="page-lede">Defaults that apply to every new run.</p>
        </div>
      </div>

      <div className="settings-groups">
        <SettingsGroup title="Defaults" desc="Pre-fill the New Run composer.">
          <SettingsRow label="Default Claude model">
            <select className="input" defaultValue="sonnet-4.5" style={{ maxWidth: 220 }}>
              <option>sonnet-4.5</option><option>opus-4.1</option><option>haiku-4.5</option>
            </select>
          </SettingsRow>
          <SettingsRow label="Default council model">
            <select className="input" defaultValue="hub-spoke" style={{ maxWidth: 260 }}>
              {models.map(m => <option key={m.id} value={m.id}>{m.name}</option>)}
            </select>
          </SettingsRow>
          <SettingsRow label="Max rounds"><input className="input input-small" defaultValue="3"/></SettingsRow>
          <SettingsRow label="Auto-post to Telegram"><Toggle on/></SettingsRow>
        </SettingsGroup>

        <SettingsGroup title="Paths & configs" desc="Where we read councils from and write artifacts to.">
          <SettingsRow label="Councils directory"><input className="input input-mono" defaultValue="~/work/acme/councils"/></SettingsRow>
          <SettingsRow label="Artifacts directory"><input className="input input-mono" defaultValue="~/work/acme/council-runs"/></SettingsRow>
          <SettingsRow label="Redact secrets in artifacts"><Toggle on/></SettingsRow>
        </SettingsGroup>

        <SettingsGroup title="Appearance" desc="Global appearance. Tweaks (toolbar) save instantly.">
          <SettingsRow label="Theme">
            <div className="seg"><button className="on">dark</button><button>light</button><button>system</button></div>
          </SettingsRow>
          <SettingsRow label="Density">
            <div className="seg"><button>compact</button><button className="on">comfortable</button></div>
          </SettingsRow>
          <SettingsRow label="Reduce motion"><Toggle/></SettingsRow>
        </SettingsGroup>

        <SettingsGroup title="Danger zone" desc="Irreversible. Be sure.">
          <SettingsRow label="Clear run history"><button className="btn-ghost"><Icon name="history" size={12}/> Clear</button></SettingsRow>
          <SettingsRow label="Reset all defaults"><button className="btn-danger"><Icon name="close" size={12}/> Reset</button></SettingsRow>
        </SettingsGroup>
      </div>
    </div>
  );
}

function SettingsGroup({ title, desc, children }: { title: string; desc: string; children: ReactNode }) {
  return (
    <div className="settings-group">
      <div className="settings-group-head">
        <div className="settings-group-title">{title}</div>
        <div className="settings-group-desc">{desc}</div>
      </div>
      {children}
    </div>
  );
}

function SettingsRow({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="settings-row">
      <label>{label}</label>
      <div>{children}</div>
    </div>
  );
}

function Toggle({ on }: { on?: boolean }) {
  const [v, setV] = useState(!!on);
  return (
    <button onClick={() => setV(!v)} style={{
      width: 38, height: 22, borderRadius: 11,
      background: v ? "var(--accent)" : "var(--surface-3)",
      border: "1px solid var(--border)",
      position: "relative", transition: "background .15s",
      display: "inline-block"
    }}>
      <span style={{
        position: "absolute", top: 2, left: v ? 18 : 2,
        width: 16, height: 16, borderRadius: "50%",
        background: v ? "var(--accent-ink)" : "var(--fg-2)",
        transition: "left .15s"
      }}/>
    </button>
  );
}
