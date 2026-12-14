export interface MoveDto {
  from: number;
  to: number;
  promotion: string | null;
  flags: number;
}

export interface HistoryMoveDto extends MoveDto {
  san: string;
  number: number;
  side: Color;
}

export interface ResultDto {
  winner: string | null;
  reason: string;
}

export interface GameDto {
  id: string;
  variant: string;
  variantName: string;
  fen: string;
  turn: string;
  status: string;
  enPassant: number;
  you: string | null;
  whitePresent: boolean;
  blackPresent: boolean;
  legalMoves: MoveDto[];
  history: HistoryMoveDto[];
  drawOfferedBy: string | null;
  result: ResultDto | null;
  checkSquare: number | null;
  setupDone: boolean;
  opponentSetupDone: boolean;
  whiteChecks: number;
  blackChecks: number;
}

export interface VariantDto {
  id: string;
  name: string;
  description: string;
}

export interface CreateGameResponse {
  id: string;
  variant: string;
  variantName: string;
}

export type Color = "white" | "black";

export type PieceKind =
  | "pawn"
  | "knight"
  | "bishop"
  | "rook"
  | "queen"
  | "king";

// What a square holds as far as the viewer is concerned: a piece, a square
// hidden by fog of war, or nothing.
export type Cell = Piece | "fog" | null;

export interface Piece {
  color: Color;
  kind: PieceKind;
}
