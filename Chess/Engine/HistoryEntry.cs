namespace Chess.Engine;

// One recorded ply: the move itself, its notation, who played it and the move
// number it belonged to. The side and number are fixed at append time because
// hidden-information views deliver a filtered list where index parity no longer
// identifies the mover.
public sealed record HistoryEntry(Move Move, string San, Color Side, int Number);
