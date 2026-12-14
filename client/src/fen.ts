import type { Cell, Color } from "./types";

export interface ParsedFen {
  board: Cell[];
  turn: Color;
}

export function parseFen(fen: string): ParsedFen {
  const parts = fen.split(" ");
  const board: Cell[] = new Array(64).fill(null);
  let rank = 7;
  let file = 0;
  for (const symbol of parts[0]) {
    if (symbol === "/") {
      rank--;
      file = 0;
      continue;
    }
    if (symbol >= "1" && symbol <= "8") {
      file += Number(symbol);
      continue;
    }
    // Fog of war: a square the viewer may not see, whatever sits on it.
    if (symbol === "?") {
      board[rank * 8 + file] = "fog";
      file++;
      continue;
    }
    const color: Color = symbol === symbol.toUpperCase() ? "white" : "black";
    board[rank * 8 + file] = { color, kind: symbol.toLowerCase() };
    file++;
  }
  return { board, turn: parts[1] === "b" ? "black" : "white" };
}
