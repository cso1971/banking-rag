import { BrowserRouter, Routes, Route } from "react-router-dom";
import Console from "./pages/Console";
import TeamMatesChat from "./pages/TeamMatesChat";

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<Console />} />
        <Route path="/team-mates-chat" element={<TeamMatesChat />} />
      </Routes>
    </BrowserRouter>
  );
}
