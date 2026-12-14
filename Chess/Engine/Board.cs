namespace Chess.Engine;

public sealed class Board
{
    private readonly Piece[] _squares = new Piece[Squares.Count];

    // Cached square of each color's king, -1 meaning "unknown". SetPiece maintains it on
    // every write; rollback paths bypass SetPiece with RawSet and restore the cache from
    // saved values instead. The cache matters because check tests run for every candidate
    // move and would otherwise scan the whole board each time.
    private readonly int[] _kingSquares = { -1, -1 };

    public Piece this[int square]
    {
        get => _squares[square];
        set => SetPiece(square, value);
    }

    public void SetPiece(int square, Piece piece)
    {
        var previous = _squares[square];
        if (previous.Type == PieceType.King && _kingSquares[(int)previous.Color] == square)
            _kingSquares[(int)previous.Color] = -1;
        _squares[square] = piece;
        if (piece.Type == PieceType.King)
            _kingSquares[(int)piece.Color] = square;
    }

    // Writes without journaling or cache maintenance; only the rollback path uses it, and
    // it always restores the king cache immediately afterwards.
    internal void RawSet(int square, Piece piece)
    {
        _squares[square] = piece;
    }

    // Falls back to a full scan when the cache was invalidated (the king was captured or
    // the write came through RawSet), re-populating the cache on success.
    public int KingSquare(Color color)
    {
        var cached = _kingSquares[(int)color];
        return cached >= 0 ? cached : FindKing(color);
    }

    internal int CachedKingSquare(Color color)
    {
        return _kingSquares[(int)color];
    }

    internal void RestoreKingSquares(int white, int black)
    {
        _kingSquares[0] = white;
        _kingSquares[1] = black;
    }

    private int FindKing(Color color)
    {
        for (var square = 0; square < Squares.Count; square++)
        {
            var piece = _squares[square];
            if (piece.Type == PieceType.King && piece.Color == color)
            {
                _kingSquares[(int)color] = square;
                return square;
            }
        }

        return -1;
    }

    public int CountPieces(Color color)
    {
        var count = 0;
        for (var square = 0; square < Squares.Count; square++)
        {
            var piece = _squares[square];
            if (!piece.IsEmpty && piece.Color == color)
                count++;
        }

        return count;
    }

    public Board Clone()
    {
        var clone = new Board();
        Array.Copy(_squares, clone._squares, Squares.Count);
        clone._kingSquares[0] = _kingSquares[0];
        clone._kingSquares[1] = _kingSquares[1];
        return clone;
    }
}