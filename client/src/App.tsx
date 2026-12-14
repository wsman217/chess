import { useEffect, useState } from "react";
import HomePage from "./pages/HomePage";
import GamePage from "./pages/GamePage";

function pathGameId(): string | null {
  const match = window.location.pathname.match(/^\/g\/([A-Za-z0-9]+)/);
  return match ? match[1] : null;
}

export default function App() {
  const [gameId, setGameId] = useState<string | null>(pathGameId);

  useEffect(() => {
    const onPopState = () => setGameId(pathGameId());
    window.addEventListener("popstate", onPopState);
    return () => window.removeEventListener("popstate", onPopState);
  }, []);

  const navigate = (path: string) => {
    window.history.pushState({}, "", path);
    setGameId(pathGameId());
  };

  const leave = () => navigate("/");

  if (gameId) {
    return <GamePage key={gameId} gameId={gameId} onLeave={leave} />;
  }

  return <HomePage onCreated={(id) => navigate(`/g/${id}`)} />;
}
