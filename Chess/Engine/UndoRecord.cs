namespace Chess.Engine;

public readonly record struct SquareChange(int Square, Piece Previous);

public struct UndoRecord
{
    public Move Move { get; init; }
    public CastlingRights PreviousCastling { get; init; }
    public int PreviousEnPassant { get; init; }
    public int PreviousHalfMoveClock { get; init; }
    public int PreviousFullMoveNumber { get; init; }
    public IGameStateExtra? PreviousExt { get; init; }
    public int PreviousWhiteKing { get; init; }
    public int PreviousBlackKing { get; init; }
    public int ChangeOffset { get; init; }
}

public static class UndoRecordExtensions
{
    public static UndoRecord ToUndoRecord(this GameState state, Move move)
    {
        return new UndoRecord
        {
            Move = move,
            PreviousCastling = state.Castling,
            PreviousEnPassant = state.EnPassantSquare,
            PreviousHalfMoveClock = state.HalfMoveClock,
            PreviousFullMoveNumber = state.FullMoveNumber,
            PreviousExt = state.ExtraState,
            PreviousWhiteKing = state.Board.CachedKingSquare(Color.White),
            PreviousBlackKing = state.Board.CachedKingSquare(Color.Black),
            ChangeOffset = state.BeginChanges()
        };
    }
}
