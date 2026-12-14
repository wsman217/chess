import type { Cell, MoveDto, Piece } from "./types";

export function squareName(square: number): string {
  return `${String.fromCharCode(97 + (square % 8))}${Math.floor(square / 8) + 1}`;
}

export function squareFromCoords(
  file: number,
  rank: number,
  orientation: string
): number {
  return orientation === "white" ? rank * 8 + file : (7 - rank) * 8 + (7 - file);
}

export function fileOf(square: number): number {
  return square % 8;
}

export function rankOf(square: number): number {
  return Math.floor(square / 8);
}

export function applyMoveForDisplay(
  board: Cell[],
  move: MoveDto,
  enPassant: number,
  moverColor: string
): Cell[] {
  const next = board.slice();
  if (move.from < 0) {
    next[move.to] = {
      color: moverColor as Piece["color"],
      kind: move.promotion ?? "",
    };
    return next;
  }
  if (move.to < 0) {
    // The piece was picked back up into the tray.
    next[move.from] = null;
    return next;
  }
  const piece = next[move.from];
  if (!piece || piece === "fog") {
    return next;
  }
  next[move.from] = null;
  const filesApart = Math.abs((move.to % 8) - (move.from % 8));
  const isCastle = (move.flags & 8) !== 0;
  if (piece.kind === "king" && isCastle) {
    // The king's travel varies in Chess960 (it can end where it started), so
    // the rook is found on the castling rank instead of being derived from
    // the king's displacement: the castling rook is the friendly rook on the
    // side of the king the destination lies on.
    const rank = Math.floor(move.from / 8);
    const kingSide = move.to % 8 === 6;
    const rookTo = rank * 8 + (kingSide ? 5 : 3);
    const kingFile = move.from % 8;
    let rookFrom = -1;
    for (let file = 0; file < 8; file++) {
      const square = rank * 8 + file;
      const candidate = next[square];
      if (
        candidate &&
        candidate !== "fog" &&
        (candidate.kind === "rook" || candidate.kind === "a") &&
        candidate.color === piece.color &&
        (kingSide ? file > kingFile : file < kingFile)
      ) {
        if (
          rookFrom < 0 ||
          Math.abs(file - (rookTo % 8)) < Math.abs((rookFrom % 8) - (rookTo % 8))
        ) {
          rookFrom = square;
        }
      }
    }
    if (rookFrom >= 0 && rookFrom !== rookTo) {
      next[rookTo] = next[rookFrom];
      next[rookFrom] = null;
    }
  }
  const isEnPassant =
    piece.kind === "pawn" &&
    filesApart === 1 &&
    move.to === enPassant &&
    next[move.to] === null;
  if (isEnPassant) {
    const victim = piece.color === "white" ? move.to - 8 : move.to + 8;
    next[victim] = null;
  }
  next[move.to] = move.promotion
    ? { color: piece.color, kind: move.promotion }
    : piece;
  return next;
}
