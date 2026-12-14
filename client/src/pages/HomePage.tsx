import { useEffect, useState } from "react";
import { createGame, getVariants } from "../api";
import type { VariantDto } from "../types";

interface HomePageProps {
  onCreated: (gameId: string) => void;
}

export default function HomePage({ onCreated }: HomePageProps) {
  const [variants, setVariants] = useState<VariantDto[]>([]);
  const [selected, setSelected] = useState<string>("standard");
  const [error, setError] = useState<string | null>(null);
  const [creating, setCreating] = useState(false);

  useEffect(() => {
    getVariants()
      .then((list) => {
        setVariants(list);
        if (list.length > 0) setSelected(list[0].id);
      })
      .catch(() => setError("Could not load variants."));
  }, []);

  const create = async () => {
    setCreating(true);
    setError(null);
    try {
      const game = await createGame(selected);
      onCreated(game.id);
    } catch {
      setError("Could not create a game.");
      setCreating(false);
    }
  };

  const joinFromLink = () => {
    const input = window.prompt("Paste a game link or room code:");
    if (!input) return;
    const trimmed = input.trim();
    const match = trimmed.match(/\/g\/([A-Za-z0-9]+)/);
    const id = match ? match[1] : trimmed;
    if (/^[A-Za-z0-9]{4,12}$/.test(id)) {
      onCreated(id);
    } else {
      setError("That does not look like a valid room code.");
    }
  };

  return (
    <div className="home">
      <h1 className="home-title">Chess</h1>
      <p className="home-subtitle">
        Create a private room and share the link to play.
      </p>

      <div className="variant-list">
        {variants.map((variant) => (
          <button
            key={variant.id}
            className={`variant-card ${selected === variant.id ? "selected" : ""}`}
            onClick={() => setSelected(variant.id)}
          >
            <div className="variant-card-name">{variant.name}</div>
            <div className="variant-card-desc">{variant.description}</div>
          </button>
        ))}
        {variants.length === 0 && !error && (
          <div className="variant-loading">Loading variants…</div>
        )}
      </div>

      {error && <div className="error-banner">{error}</div>}

      <div className="home-actions">
        <button className="btn btn-primary" onClick={create} disabled={creating}>
          {creating ? "Creating…" : "Create game"}
        </button>
        <button className="btn btn-ghost" onClick={joinFromLink}>
          Join with a link
        </button>
      </div>
    </div>
  );
}
