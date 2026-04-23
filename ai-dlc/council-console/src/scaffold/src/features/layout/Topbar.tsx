import Icon from "../icons/Icon";
import TweaksPanel from "./TweaksPanel";

export default function Topbar({ tweaksOpen, setTweaksOpen }: {
  tweaksOpen: boolean; setTweaksOpen: (v: boolean) => void;
}) {
  return (
    <header className="topbar">
      <div className="topbar-search">
        <Icon name="search" size={14}/>
        <input placeholder="Search runs, topics, agents, artifacts…"/>
        <span className="kbd">⌘K</span>
      </div>
      <div className="topbar-actions">
        <button className="icon-btn" title="Notifications"><Icon name="bell" size={15}/></button>
        <button className="icon-btn" title="Docs"><Icon name="book" size={15}/></button>
        <div className="user-chip">
          <span className="user-avatar">SF</span>
          <span className="user-name">simone</span>
        </div>
      </div>
      {tweaksOpen && <TweaksPanel close={() => setTweaksOpen(false)}/>}
    </header>
  );
}
