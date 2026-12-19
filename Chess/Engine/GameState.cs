using Chess.Engine.Pieces;

namespace Chess.Engine;

public sealed class GameState(PieceCatalog? pieces = null)
{
    private SquareChange[] _changes = new SquareChange[1024];
    private int _changeCount;

    public PieceCatalog Pieces { get; } = pieces ?? StandardPieces.Catalog;

    public Board Board { get; } = new();
    public Color SideToMove { get; set; } = Color.White;
    public CastlingRights Castling { get; set; } = CastlingRights.None;
    public int EnPassantSquare { get; set; } = -1;
    public int HalfMoveClock { get; set; }
    public int FullMoveNumber { get; set; } = 1;
    public CastlingGeometry CastlingGeometry { get; set; } = CastlingGeometry.Standard;
    public IGameStateExtra? ExtraState { get; set; }

    /// <summary>
    /// Adds the current square occupant to the changes before updating the piece. This allows for keeping the undo
    /// trail complete for both real and simulated moves.
    /// </summary>
    /// <param name="square">The square to be set.</param>
    /// <param name="piece">The piece to set the square to.</param>
    public void RecordSet(int square, Piece piece)
    {
        if (_changeCount == _changes.Length)
        {
            Array.Resize(ref _changes, _changes.Length + 1024);
        }
        _changes[_changeCount++] = new SquareChange(square, Board[square]);
        Board.SetPiece(square, piece);
    }

    internal int BeginChanges()
    {
        return _changeCount;
    }
    
    internal void RollbackChanges(UndoRecord record)
    {
        for (var i = _changeCount - 1; i >= record.ChangeOffset; i--)
        {
            var change = _changes[i];
            Board.RawSet(change.Square, change.Previous);
        }

        _changeCount = record.ChangeOffset;
        Board.SetKingSquares(record.PreviousWhiteKing, record.PreviousBlackKing);
        
        Castling = record.PreviousCastling;
        EnPassantSquare = record.PreviousEnPassant;
        HalfMoveClock = record.PreviousHalfMoveClock;
        FullMoveNumber = record.PreviousFullMoveNumber;
        ExtraState = record.PreviousExt;
        SideToMove = SideToMove.Opposite();
    }

    public GameState Clone()
    {
        var clone = new GameState(Pieces)
        {
            SideToMove = SideToMove,
            Castling = Castling,
            EnPassantSquare = EnPassantSquare,
            HalfMoveClock = HalfMoveClock,
            FullMoveNumber = FullMoveNumber,
            CastlingGeometry = CastlingGeometry,
            ExtraState = ExtraState?.Clone()
        };
        for (var square = 0; square < Squares.Count; square++)
        {
            clone.Board.RawSet(square, Board[square]);
        }
        clone.Board.SetKingSquares(
            Board.CachedKingSquare(Color.White),
            Board.CachedKingSquare(Color.Black));
        return clone;
    }
}