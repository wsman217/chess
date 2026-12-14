import type { Color, Piece } from "../types";
import PieceSprite from "./PieceSprite";

export interface ReturnablePiece {
  square: number;
  piece: Piece;
}

interface PieceTrayProps {
  tray: string[];
  selected: string | null;
  onSelect: (symbol: string | null) => void;
  returnable: ReturnablePiece | null;
  onReturn: () => void;
  disabled: boolean;
  color: Color;
}

// Standard army first so the tray reads back-rank-then-pawns no matter how
// the server ordered the unplaced pieces; anything else follows alphabetically.
const DISPLAY_ORDER = ["k", "q", "r", "b", "n", "p"];

const PIECE_NAMES: Record<string, string> = {
  k: "king",
  q: "queen",
  r: "rook",
  b: "bishop",
  n: "knight",
  p: "pawn",
};

interface TrayGroup {
  symbol: string;
  count: number;
}

function groupTray(tray: string[]): TrayGroup[] {
  const counts = new Map<string, number>();
  for (const symbol of tray) counts.set(symbol, (counts.get(symbol) ?? 0) + 1);
  const ordered = [
    ...DISPLAY_ORDER.filter((symbol) => counts.has(symbol)),
    ...[...counts.keys()].filter((symbol) => !DISPLAY_ORDER.includes(symbol)).sort(),
  ];
  return ordered.map((symbol) => ({ symbol, count: counts.get(symbol)! }));
}

function pieceName(symbol: string): string {
  return PIECE_NAMES[symbol] ?? symbol.toUpperCase();
}

export default function PieceTray({
  tray,
  selected,
  onSelect,
  returnable,
  onReturn,
  disabled,
  color,
}: PieceTrayProps) {
  const groups = groupTray(tray);

  return (
    <div className="piece-tray">
      <div className="tray-title">
        Tray <span className="tray-count-label">{tray.length}</span>
      </div>
      {returnable && (
        <button className="tray-return" onClick={onReturn} disabled={disabled}>
          ↩ Return {pieceName(returnable.piece.kind)} to tray
        </button>
      )}
      {groups.length > 0 ? (
        <div className="tray-grid">
          {groups.map(({ symbol, count }) => (
            <button
              key={symbol}
              className={`tray-item ${selected === symbol ? "selected" : ""}`}
              onClick={() => onSelect(selected === symbol ? null : symbol)}
              disabled={disabled}
              title={`${count} × ${pieceName(symbol)}`}
            >
              <PieceSprite
                piece={{ color, kind: symbol }}
                className="tray-piece"
              />
              {count > 1 && <span className="tray-badge">{count}</span>}
            </button>
          ))}
        </div>
      ) : (
        !returnable && <div className="tray-empty">All pieces placed.</div>
      )}
    </div>
  );
}
