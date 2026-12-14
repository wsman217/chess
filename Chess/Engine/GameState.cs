namespace Chess.Engine;

public sealed class GameState
{
    // Append-only journal of every square write. Each entry keeps the value it overwrote,
    // so undoing a move means replaying entries backwards from a recorded offset. The buffer
    // grows as needed and is shared by all moves played so far; rollbacks only truncate it.
    private SquareChange[] _changes = new SquareChange[1024];
    private int _changeCount;

    public GameState(PieceCatalog? pieces = null)
    {
        Pieces = pieces ?? StandardPieces.Catalog;
    }

    /// <summary>The catalog this position's pieces are written in.</summary>
    public PieceCatalog Pieces { get; }

    public Board Board { get; } = new();
    public Color SideToMove { get; set; } = Color.White;
    public CastlingRights Castling { get; set; } = CastlingRights.None;
    public int EnPassantSquare { get; set; } = -1;
    public int HalfmoveClock { get; set; }
    public int FullmoveNumber { get; set; } = 1;
    public CastlingGeometry CastlingGeometry { get; set; } = CastlingGeometry.Standard;
    public IGameStateExt? Ext { get; set; }

    // Journals the current occupant before writing, so RecordSet is the single entry point
    // that keeps the undo trail complete for both real moves and simulated ones.
    public void RecordSet(int square, Piece piece)
    {
        if (_changeCount == _changes.Length)
            Array.Resize(ref _changes, _changes.Length * 2);
        _changes[_changeCount++] = new SquareChange(square, Board[square]);
        Board.SetPiece(square, piece);
    }

    // Marks the journal position before a move is applied; rollback rewinds to it.
    internal int BeginChanges()
    {
        return _changeCount;
    }

    // Restores squares in reverse write order, truncates the journal back to the offset and
    // re-installs the saved king cache, which RawSet deliberately leaves untouched.
    internal void RollbackChanges(int offset, int whiteKing, int blackKing)
    {
        for (var i = _changeCount - 1; i >= offset; i--)
        {
            var change = _changes[i];
            Board.RawSet(change.Square, change.Previous);
        }

        _changeCount = offset;
        Board.RestoreKingSquares(whiteKing, blackKing);
    }

    public GameState Clone()
    {
        var clone = new GameState(Pieces)
        {
            SideToMove = SideToMove,
            Castling = Castling,
            EnPassantSquare = EnPassantSquare,
            HalfmoveClock = HalfmoveClock,
            FullmoveNumber = FullmoveNumber,
            CastlingGeometry = CastlingGeometry,
            Ext = Ext?.Clone()
        };
        for (var square = 0; square < Squares.Count; square++)
            clone.Board.RawSet(square, Board[square]);
        clone.Board.RestoreKingSquares(
            Board.CachedKingSquare(Color.White),
            Board.CachedKingSquare(Color.Black));
        return clone;
    }
}