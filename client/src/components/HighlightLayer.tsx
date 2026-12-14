import type { Color, MoveDto } from "../types";

interface HighlightLayerProps {
  orientation: Color;
  selected: number | null;
  targets: { square: number; capture: boolean }[];
  lastMove: MoveDto | null;
  checkSquare: number | null;
}

function screenSquare(square: number, orientation: Color): number {
  const file = square % 8;
  const rank = Math.floor(square / 8);
  return orientation === "white"
    ? (7 - rank) * 8 + file
    : rank * 8 + (7 - file);
}

export default function HighlightLayer({
  orientation,
  selected,
  targets,
  lastMove,
  checkSquare,
}: HighlightLayerProps) {
  const classes = new Map<number, string[]>();

  const add = (square: number, cls: string) => {
    if (square < 0 || square > 63) return;
    const screen = screenSquare(square, orientation);
    const list = classes.get(screen) ?? [];
    list.push(cls);
    classes.set(screen, list);
  };

  if (lastMove) {
    add(lastMove.from, "hl-last");
    add(lastMove.to, "hl-last");
  }
  if (selected !== null) {
    add(selected, "hl-selected");
  }
  for (const target of targets) {
    add(target.square, target.capture ? "hl-capture" : "hl-target");
  }
  if (checkSquare !== null) {
    add(checkSquare, "hl-check");
  }

  const cells = [];
  for (let screen = 0; screen < 64; screen++) {
    const cls = classes.get(screen);
    cells.push(
      <div
        key={screen}
        className={cls ? `hl-cell ${cls.join(" ")}` : "hl-cell"}
      />
    );
  }

  return <div className="highlight-layer">{cells}</div>;
}
