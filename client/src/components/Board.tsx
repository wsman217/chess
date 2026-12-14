import { useRef, useState } from "react";
import type { Cell, Color, MoveDto } from "../types";
import HighlightLayer from "./HighlightLayer";
import PieceSprite from "./PieceSprite";

export interface PlacementInteraction {
  targets: number[];
  onPlace: (square: number) => void;
  onCancel: () => void;
}

interface BoardProps {
  board: Cell[];
  orientation: Color;
  legalMoves: MoveDto[];
  lastMove: MoveDto | null;
  checkSquare: number | null;
  interactive: boolean;
  onMove: (from: number, to: number) => void;
  selected: number | null;
  onSelect: (square: number | null) => void;
  placement?: PlacementInteraction | null;
  setupOwnColor?: Color | null;
}

interface DragState {
  from: number;
  x: number;
  y: number;
  active: boolean;
  size: number;
}

const FLAG_CAPTURE = 1;

function actualSquare(screen: number, orientation: Color): number {
  const row = Math.floor(screen / 8);
  const col = screen % 8;
  return orientation === "white"
    ? (7 - row) * 8 + col
    : row * 8 + (7 - col);
}

export default function Board({
  board,
  orientation,
  legalMoves,
  lastMove,
  checkSquare,
  interactive,
  onMove,
  selected,
  onSelect,
  placement,
  setupOwnColor,
}: BoardProps) {
  const boardRef = useRef<HTMLDivElement>(null);
  const startRef = useRef({ x: 0, y: 0 });
  const pressRef = useRef<{ square: number; wasSelected: boolean } | null>(null);
  const [drag, setDrag] = useState<DragState | null>(null);

  const squareAt = (clientX: number, clientY: number): number | null => {
    const rect = boardRef.current?.getBoundingClientRect();
    if (!rect) return null;
    const size = rect.width / 8;
    const col = Math.floor((clientX - rect.left) / size);
    const row = Math.floor((clientY - rect.top) / size);
    if (col < 0 || col > 7 || row < 0 || row > 7) return null;
    return orientation === "white"
      ? (7 - row) * 8 + col
      : row * 8 + (7 - col);
  };

  const isLegalTarget = (from: number, to: number): boolean =>
    legalMoves.some((move) => move.from === from && move.to === to);

  const handlePointerDown = (event: React.PointerEvent<HTMLDivElement>) => {
    if (!interactive) return;
    const square = squareAt(event.clientX, event.clientY);
    if (square === null) return;

    if (placement) {
      if (placement.targets.includes(square)) placement.onPlace(square);
      else placement.onCancel();
      return;
    }

    if (selected !== null && square !== selected && isLegalTarget(selected, square)) {
      onMove(selected, square);
      onSelect(null);
      return;
    }

    const piece = board[square];
    const hasLegalMove = legalMoves.some((move) => move.from === square);
    // During setup a piece with nowhere to go must still be selectable, or a
    // full board could never pick a piece back up into the tray.
    const setupSelectable =
      setupOwnColor != null && piece !== null && piece !== "fog" && piece.color === setupOwnColor;
    if (piece && piece !== "fog" && (hasLegalMove || setupSelectable)) {
      const rect = boardRef.current?.getBoundingClientRect();
      startRef.current = { x: event.clientX, y: event.clientY };
      pressRef.current = { square, wasSelected: selected === square };
      onSelect(square);
      setDrag({
        from: square,
        x: event.clientX,
        y: event.clientY,
        active: false,
        size: rect ? rect.width / 8 : 64,
      });
      boardRef.current?.setPointerCapture(event.pointerId);
    } else {
      pressRef.current = null;
      onSelect(null);
    }
  };

  const handlePointerMove = (event: React.PointerEvent<HTMLDivElement>) => {
    if (!drag) return;
    const distance = Math.hypot(
      event.clientX - startRef.current.x,
      event.clientY - startRef.current.y
    );
    if (!drag.active && distance < 4) return;
    setDrag({ ...drag, x: event.clientX, y: event.clientY, active: true });
  };

  const handlePointerUp = (event: React.PointerEvent<HTMLDivElement>) => {
    if (!drag) return;
    const from = drag.from;
    if (drag.active) {
      const square = squareAt(event.clientX, event.clientY);
      if (square !== null && square !== from && isLegalTarget(from, square)) {
        onMove(from, square);
        onSelect(null);
      }
    } else if (pressRef.current?.wasSelected && isLegalTarget(from, from)) {
      // A Chess960 king that starts on its castling destination has a legal
      // move from its own square; a second click on the selected piece plays it.
      onMove(from, from);
      onSelect(null);
    }
    pressRef.current = null;
    setDrag(null);
  };

  const targets = placement
    ? placement.targets.map((square) => ({ square, capture: false }))
    : selected === null
      ? []
      : legalMoves
          .filter((move) => move.from === selected)
          .map((move) => ({
            square: move.to,
            capture: (move.flags & FLAG_CAPTURE) !== 0,
          }));

  const dragPiece = drag?.active ? board[drag.from] : null;

  const cells = [];
  for (let screen = 0; screen < 64; screen++) {
    const square = actualSquare(screen, orientation);
    const file = square % 8;
    const rank = Math.floor(square / 8);
    const light = (file + rank) % 2 === 1;
    cells.push(
      <div key={screen} className={`square ${light ? "light" : "dark"}`}>
        {board[square] === "fog" && <div className="fog-cover" />}
        {screen % 8 === 0 && (
          <span className="coord coord-rank">{rank + 1}</span>
        )}
        {screen >= 56 && (
          <span className="coord coord-file">{String.fromCharCode(97 + file)}</span>
        )}
      </div>
    );
  }

  return (
    <div
      className="board"
      ref={boardRef}
      onPointerDown={handlePointerDown}
      onPointerMove={handlePointerMove}
      onPointerUp={handlePointerUp}
    >
      <div className="square-layer">{cells}</div>
      <HighlightLayer
        orientation={orientation}
        selected={placement ? null : selected}
        targets={targets}
        lastMove={lastMove}
        checkSquare={checkSquare}
      />
      <div className="piece-layer">
        {Array.from({ length: 64 }, (_, screen) => {
          const square = actualSquare(screen, orientation);
          const piece = board[square];
          const hidden = drag?.active && drag.from === square;
          return (
            <div key={screen} className="piece-cell">
              {piece &&
                piece !== "fog" &&
                !hidden && <PieceSprite piece={piece} />}
            </div>
          );
        })}
      </div>
      {drag?.active && dragPiece && dragPiece !== "fog" && (
        <div
          className="drag-ghost"
          style={{
            left: drag.x,
            top: drag.y,
            width: drag.size,
            height: drag.size,
          }}
        >
          <PieceSprite piece={dragPiece} />
        </div>
      )}
    </div>
  );
}
