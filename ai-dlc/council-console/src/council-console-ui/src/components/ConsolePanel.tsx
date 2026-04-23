import { useEffect, useRef } from "react";
import type { LogLine } from "../api";

const PANEL_STYLE: React.CSSProperties = {
  display: "flex",
  flexDirection: "column",
  minHeight: 0,
  border: "1px solid #333",
  borderRadius: 6,
  overflow: "hidden",
  background: "#0d1117",
};

const HEADER_STYLE: React.CSSProperties = {
  padding: "8px 12px",
  fontWeight: 600,
  fontSize: 12,
  background: "#161b22",
  borderBottom: "1px solid #333",
  flexShrink: 0,
};

const BODY_STYLE: React.CSSProperties = {
  flex: 1,
  overflow: "auto",
  padding: 8,
  fontFamily: "ui-monospace, monospace",
  fontSize: 12,
  lineHeight: 1.5,
  whiteSpace: "pre-wrap",
  wordBreak: "break-word",
};

interface ConsolePanelProps {
  title: string;
  lines: LogLine[];
  accentColor?: string;
}

export function ConsolePanel({
  title,
  lines,
  accentColor = "#58a6ff",
}: ConsolePanelProps) {
  const bottomRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [lines.length]);

  return (
    <div style={PANEL_STYLE}>
      <div
        style={{
          ...HEADER_STYLE,
          borderLeft: `3px solid ${accentColor}`,
        }}
      >
        {title}
      </div>
      <div style={BODY_STYLE}>
        {lines.map((line, i) => (
          <div
            key={`${line.ts}-${i}`}
            style={{
              marginBottom: 2,
              ...(line.intermediate === true && {
                fontSize: 11,
                opacity: 0.9,
                marginLeft: 8,
                borderLeft: "2px solid #30363d",
                paddingLeft: 6,
              }),
            }}
          >
            <span style={{ color: "#8b949e", marginRight: 8 }}>
              {line.ts ? new Date(line.ts).toLocaleTimeString() : ""}
            </span>
            {line.intermediate === true && (
              <span style={{ color: "#6e7681", marginRight: 6 }}>[step]</span>
            )}
            {line.text}
          </div>
        ))}
        <div ref={bottomRef} />
      </div>
    </div>
  );
}
