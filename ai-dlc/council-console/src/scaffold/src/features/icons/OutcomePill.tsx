import type { Outcome } from "@/lib/api";

export default function OutcomePill({ outcome }: { outcome: Outcome }) {
  if (!outcome || outcome === "running") return <span className="pill pill-running"><span className="pill-dot"/> running</span>;
  return <span className={"pill pill-" + outcome}>{outcome}</span>;
}
