import { useEffect, useState } from "react";
import Icon from "@/features/icons/Icon";
import { api } from "@/lib/api";
import type { Channel, Delivery, TelegramStatus } from "@/lib/api";

export default function Telegram() {
  const [list, setList] = useState<Channel[] | null>(null);
  const [status, setStatus] = useState<TelegramStatus | null>(null);
  const [selectedName, setSelectedName] = useState<string | null>(null);
  const [deliveries, setDeliveries] = useState<Delivery[]>([]);

  useEffect(() => {
    api.telegramStatus().then(setStatus);
    api.listChannels().then(arr => {
      setList(arr);
      if (arr[0]) setSelectedName(arr[0].name);
    });
  }, []);

  useEffect(() => {
    if (!selectedName) return;
    api.listDeliveries(selectedName).then(setDeliveries);
  }, [selectedName]);

  const selected = list?.find(c => c.name === selectedName) ?? null;

  return (
    <div className="page">
      <div className="page-head">
        <div>
          <div className="eyebrow mono">Delivery</div>
          <h1 className="page-title">Telegram channels</h1>
          <p className="page-lede">Publish council outcomes and live updates to Telegram. Define triggers; subscribers receive them in seconds.</p>
        </div>
        <div className="page-actions"><button className="btn-ghost"><Icon name="plus" size={13}/> New channel</button></div>
      </div>

      <div className="telegram-status">
        <span className={"status-light " + (status?.connected ? "live" : "")}/>
        <div>
          <div style={{ fontWeight: 500 }}>mcp-telegram {status?.connected ? "connected" : "disconnected"}</div>
          <div className="muted mono" style={{ fontSize: "var(--fs-xs)" }}>
            bot @{status?.botHandle ?? "—"} · {status?.activeChannels ?? 0} active channels · {status?.deliveriesToday ?? 0} deliveries today
          </div>
        </div>
        <span className="spacer"/>
        <button className="btn-ghost"><Icon name="settings" size={13}/> Configure</button>
      </div>

      <div className="telegram-layout">
        <div className="channel-list">
          {(list ?? []).map(c => (
            <button key={c.name}
              className={"channel-row" + (selectedName === c.name ? " selected" : "")}
              onClick={() => setSelectedName(c.name)}>
              <Icon name="send" size={14} style={{ color: c.state === "live" ? "var(--accent)" : "var(--muted)" }}/>
              <div>
                <div className="channel-name">{c.name}</div>
                <div className="channel-purpose muted">{c.purpose}</div>
              </div>
              <div className="channel-meta">
                <div className="mono muted">{c.subscribers} subs</div>
                <div className="mono muted" style={{ marginTop: 2 }}>{c.lastDelivery}</div>
              </div>
              <span className={"channel-state mono " + (c.state === "live" ? "channel-live" : "channel-paused")}>{c.state}</span>
            </button>
          ))}
        </div>

        {selected && (
          <div className="channel-detail">
            <div className="channel-detail-head">
              <div>
                <span className="muted mono" style={{ fontSize: "var(--fs-xs)" }}>CHANNEL</span>
                <div className="channel-detail-name">{selected.name}</div>
              </div>
              <span className={"channel-state mono " + (selected.state === "live" ? "channel-live" : "channel-paused")}>{selected.state}</span>
            </div>
            <div className="muted" style={{ fontSize: "var(--fs-sm)" }}>{selected.purpose}</div>

            <div className="detail-section">
              <div className="detail-label mono">Triggers</div>
              <div className="trigger-form">
                {selected.triggers.map((t, i) => (
                  <div key={i} className="trigger-row">
                    <span className="trigger-when mono">WHEN</span>
                    <span className="mono" style={{ flex: 1, padding: "6px 10px", background: "var(--bg-1)", border: "1px solid var(--border)", borderRadius: 6, fontSize: "var(--fs-xs)" }}>{t}</span>
                    <button className="icon-btn"><Icon name="edit" size={12}/></button>
                  </div>
                ))}
                <button className="btn-ghost" style={{ alignSelf: "flex-start" }}><Icon name="plus" size={12}/> Add trigger</button>
              </div>
            </div>

            <div className="detail-section">
              <div className="detail-label mono">Recent deliveries</div>
              <div className="deliveries">
                {deliveries.map((d, i) => (
                  <div key={i} className="delivery-row">
                    <span className="mono muted" style={{ width: 90 }}>{d.when}</span>
                    <span style={{ flex: 1 }}>{d.what}</span>
                    <span className={"pill pill-" + d.outcome}>{d.outcome}</span>
                  </div>
                ))}
              </div>
            </div>

            <div className="detail-section">
              <div className="detail-label mono">Subscribers</div>
              <div className="detail-stats">
                <span>{selected.subscribers} members</span>
                <button className="link-btn">Manage <Icon name="chevron" size={12}/></button>
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
