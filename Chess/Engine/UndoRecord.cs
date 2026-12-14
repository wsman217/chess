namespace Chess.Engine;

// Snapshot of everything one move changed that is not a square write: the square journal
// offset plus the scalar state BeginMove overwrote. Restoring all of it is what makes
// make/unmake exact.
public readonly record struct SquareChange(int Square, Piece Previous);

public struct UndoRecord
{
    public Move Move { get; set; }
    public CastlingRights PreviousCastling { get; set; }
    public int PreviousEnPassant { get; set; }
    public int PreviousHalfmoveClock { get; set; }
    public int PreviousFullmoveNumber { get; set; }
    public IGameStateExt? PreviousExt { get; set; }
    public int PreviousWhiteKing { get; set; }
    public int PreviousBlackKing { get; set; }
    public int ChangeOffset { get; set; }
}