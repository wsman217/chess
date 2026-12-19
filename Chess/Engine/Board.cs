namespace Chess.Engine;

public sealed class Board
{
    private readonly Piece[] _squares = new Piece[Squares.Count];
    
    private readonly int[] _kingSquares = [-1, -1];

    public Piece this[int square] => _squares[square];

    public void SetPiece(int square, Piece piece)
    {
        var previous = _squares[square];
        if (previous.Def is IRoyal && _kingSquares[(int)previous.Color] == square)
            _kingSquares[(int)previous.Color] = -1;
        _squares[square] = piece;
        if (piece.Def is IRoyal)
            _kingSquares[(int)piece.Color] = square;
    }

    internal void RawSet(int square, Piece piece)
    {
        _squares[square] = piece;
    }
    
    public int KingSquare(Color color)
    {
        var cached = _kingSquares[(int)color];
        return cached >= 0 ? cached : FindKing(color);
    }

    internal int CachedKingSquare(Color color)
    {
        return _kingSquares[(int)color];
    }

    internal void SetKingSquares(int white, int black)
    {
        _kingSquares[0] = white;
        _kingSquares[1] = black;
    }

    private int FindKing(Color color)
    {
        for (var square = 0; square < Squares.Count; square++)
        {
            var piece = _squares[square];
            if (piece.Def is not IRoyal || piece.Color != color)
            {
                continue;
            }
            _kingSquares[(int)color] = square;
            return square;
        }

        return -1;
    }
}