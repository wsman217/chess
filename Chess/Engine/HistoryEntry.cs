namespace Chess.Engine;

public sealed record HistoryEntry(Move Move, string San, Color Side, int MoveNumber);
