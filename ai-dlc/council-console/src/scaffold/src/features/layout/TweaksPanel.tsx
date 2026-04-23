import { useState } from "react";
import Icon from "../icons/Icon";

export default function TweaksPanel({ close }: { close: () => void }) {
  const [theme, setTheme] = useState(document.documentElement.dataset.theme ?? "dark");
  const [density, setDensity] = useState(document.documentElement.dataset.density ?? "comfortable");
  const [accent, setAccent] = useState(document.documentElement.dataset.accent ?? "lime");

  const apply = (k: "theme" | "density" | "accent", v: string) => {
    document.documentElement.dataset[k] = v;
    if (k === "theme") setTheme(v);
    if (k === "density") setDensity(v);
    if (k === "accent") setAccent(v);
    window.parent.postMessage({ type: "__edit_mode_set_keys", edits: { [k]: v } }, "*");
  };

  return (
    <div className="tweaks-panel" onClick={e => e.stopPropagation()}>
      <div className="tweaks-head">
        <div className="tweaks-title">Tweaks</div>
        <button className="icon-btn" onClick={close}><Icon name="close" size={14}/></button>
      </div>
      <div className="tweaks-row">
        <label>Theme</label>
        <div className="seg">
          <button className={theme === "dark" ? "on" : ""} onClick={() => apply("theme", "dark")}>dark</button>
          <button className={theme === "light" ? "on" : ""} onClick={() => apply("theme", "light")}>light</button>
        </div>
      </div>
      <div className="tweaks-row">
        <label>Density</label>
        <div className="seg">
          <button className={density === "compact" ? "on" : ""} onClick={() => apply("density", "compact")}>compact</button>
          <button className={density === "comfortable" ? "on" : ""} onClick={() => apply("density", "comfortable")}>comfortable</button>
        </div>
      </div>
      <div className="tweaks-row">
        <label>Accent</label>
        <div className="seg">
          <button className={accent === "lime" ? "on" : ""} onClick={() => apply("accent", "lime")}>lime</button>
          <button className={accent === "blue" ? "on" : ""} onClick={() => apply("accent", "blue")}>blue</button>
          <button className={accent === "violet" ? "on" : ""} onClick={() => apply("accent", "violet")}>violet</button>
          <button className={accent === "amber" ? "on" : ""} onClick={() => apply("accent", "amber")}>amber</button>
        </div>
      </div>
      <div className="tweaks-hint">Tweaks are saved to disk and survive reload.</div>
    </div>
  );
}
