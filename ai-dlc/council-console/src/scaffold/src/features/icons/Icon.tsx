import type { CSSProperties } from "react";

type IconName =
  | "search" | "plus" | "sparkle" | "home" | "activity" | "history" | "grid"
  | "users" | "file" | "send" | "settings" | "bell" | "arrow" | "chevron"
  | "chevronDown" | "play" | "pause" | "stop" | "copy" | "download" | "filter"
  | "close" | "check" | "dot" | "more" | "book" | "quill" | "message" | "wrench"
  | "eye" | "git" | "split" | "stack" | "shield" | "zap" | "flask" | "edit" | "circle";

const PATHS: Record<IconName, JSX.Element> = {
  search: <><circle cx="11" cy="11" r="7"/><path d="m20 20-3.5-3.5"/></>,
  plus: <path d="M12 5v14M5 12h14"/>,
  sparkle: <path d="M12 3v4M12 17v4M3 12h4M17 12h4M5.5 5.5l2.8 2.8M15.7 15.7l2.8 2.8M18.5 5.5l-2.8 2.8M8.3 15.7l-2.8 2.8"/>,
  home: <path d="m3 10 9-7 9 7v10a2 2 0 0 1-2 2h-4v-7h-6v7H5a2 2 0 0 1-2-2z"/>,
  activity: <path d="M22 12h-4l-3 9L9 3l-3 9H2"/>,
  history: <><path d="M3 12a9 9 0 1 0 3-6.7L3 8"/><path d="M3 3v5h5"/><path d="M12 7v5l3 2"/></>,
  grid: <><rect x="3" y="3" width="7" height="7" rx="1"/><rect x="14" y="3" width="7" height="7" rx="1"/><rect x="3" y="14" width="7" height="7" rx="1"/><rect x="14" y="14" width="7" height="7" rx="1"/></>,
  users: <><circle cx="9" cy="8" r="3.5"/><path d="M3 20c0-3 2.7-5.5 6-5.5s6 2.5 6 5.5"/><circle cx="17" cy="9" r="2.5"/><path d="M15 14.5c2.7 0 5 2 5 4.5"/></>,
  file: <><path d="M14 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9z"/><path d="M14 3v6h6"/></>,
  send: <><path d="m22 2-7 20-4-9-9-4z"/><path d="m22 2-11 11"/></>,
  settings: <><circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 4.6 9 1.65 1.65 0 0 0 4.27 7.18l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c0 .66.39 1.25 1 1.51H21a2 2 0 0 1 0 4h-.09c-.61.26-1 .85-1 1.51z"/></>,
  bell: <><path d="M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9"/><path d="M10.3 21a1.94 1.94 0 0 0 3.4 0"/></>,
  arrow: <path d="M5 12h14M13 5l7 7-7 7"/>,
  chevron: <path d="m9 18 6-6-6-6"/>,
  chevronDown: <path d="m6 9 6 6 6-6"/>,
  play: <polygon points="6 4 20 12 6 20 6 4"/>,
  pause: <><rect x="6" y="5" width="4" height="14"/><rect x="14" y="5" width="4" height="14"/></>,
  stop: <rect x="5" y="5" width="14" height="14" rx="1"/>,
  copy: <><rect x="8" y="8" width="13" height="13" rx="2"/><path d="M4 16V5a2 2 0 0 1 2-2h11"/></>,
  download: <><path d="M12 3v14"/><path d="m7 12 5 5 5-5"/><path d="M4 21h16"/></>,
  filter: <path d="M4 5h16l-6 8v6l-4-2v-4z"/>,
  close: <path d="M18 6 6 18M6 6l12 12"/>,
  check: <path d="m5 12 5 5 10-11"/>,
  dot: <circle cx="12" cy="12" r="4" fill="currentColor"/>,
  more: <><circle cx="5" cy="12" r="1.2" fill="currentColor"/><circle cx="12" cy="12" r="1.2" fill="currentColor"/><circle cx="19" cy="12" r="1.2" fill="currentColor"/></>,
  book: <><path d="M4 4v16a2 2 0 0 0 2 2h14V6a2 2 0 0 0-2-2z"/><path d="M4 4a2 2 0 0 1 2-2h12v18H6a2 2 0 0 0-2 2"/></>,
  quill: <><path d="M3 21c3-8 8-13 16-16"/><path d="M3 21c2-1 3-2 4-4"/><path d="M15 8l3 3"/></>,
  message: <path d="M21 11.5a8.4 8.4 0 0 1-.9 3.8 8.5 8.5 0 0 1-7.6 4.7 8.4 8.4 0 0 1-3.8-.9L3 21l1.9-5.7a8.5 8.5 0 0 1 16.1-3.8z"/>,
  wrench: <path d="M14.7 6.3a5 5 0 0 0 6.3 6.3L17 17l-4-4-6 6-3-3 6-6-4-4z"/>,
  eye: <><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/></>,
  git: <><circle cx="6" cy="6" r="2"/><circle cx="18" cy="18" r="2"/><circle cx="6" cy="18" r="2"/><path d="M6 8v8"/><path d="M18 16V9a3 3 0 0 0-3-3H9"/></>,
  split: <><path d="M6 3v4a3 3 0 0 0 3 3h6a3 3 0 0 1 3 3v4"/><path d="M6 21V10"/><path d="M18 21v-4"/><circle cx="6" cy="3" r="1.5"/><circle cx="18" cy="21" r="1.5"/></>,
  stack: <><path d="m2 7 10-4 10 4-10 4z"/><path d="m2 12 10 4 10-4"/><path d="m2 17 10 4 10-4"/></>,
  shield: <path d="M12 3 4 6v6c0 5 3.5 8.5 8 9 4.5-.5 8-4 8-9V6z"/>,
  zap: <path d="m13 2-9 12h8l-1 8 9-12h-8z"/>,
  flask: <><path d="M9 3h6"/><path d="M10 3v6L4 20a1 1 0 0 0 .9 1.5h14.2A1 1 0 0 0 20 20l-6-11V3"/></>,
  edit: <><path d="M12 20h9"/><path d="M16.5 3.5a2.1 2.1 0 1 1 3 3L7 19l-4 1 1-4z"/></>,
  circle: <circle cx="12" cy="12" r="9"/>
};

export default function Icon({ name, size = 16, className, style }: {
  name: IconName; size?: number; className?: string; style?: CSSProperties;
}) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="none"
         stroke="currentColor" strokeWidth={1.6} strokeLinecap="round" strokeLinejoin="round"
         className={className} style={style}>
      {PATHS[name]}
    </svg>
  );
}
