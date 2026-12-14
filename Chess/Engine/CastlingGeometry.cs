namespace Chess.Engine;

// Castling is described entirely by squares rather than fixed files so the same code serves
// standard chess and Chess960, where the king and rooks start on arbitrary files. Destinations
// are fixed by the rules (king to g1/c1, rook to f1/d1); in Chess960 a piece may already stand
// on its destination, which move application handles by vacating both start squares first.
public readonly struct CastlingGeometry : IEquatable<CastlingGeometry>
{
    public int WhiteKingStart { get; }
    public int BlackKingStart { get; }
    public int WhiteKingRookStart { get; }
    public int WhiteQueenRookStart { get; }
    public int BlackKingRookStart { get; }
    public int BlackQueenRookStart { get; }

    public static CastlingGeometry Standard { get; } = new(
        4,
        60,
        7,
        0,
        63,
        56);

    public CastlingGeometry(
        int whiteKingStart,
        int blackKingStart,
        int whiteKingRookStart,
        int whiteQueenRookStart,
        int blackKingRookStart,
        int blackQueenRookStart)
    {
        WhiteKingStart = whiteKingStart;
        BlackKingStart = blackKingStart;
        WhiteKingRookStart = whiteKingRookStart;
        WhiteQueenRookStart = whiteQueenRookStart;
        BlackKingRookStart = blackKingRookStart;
        BlackQueenRookStart = blackQueenRookStart;
    }

    public int KingStart(Color color)
    {
        return color == Color.White ? WhiteKingStart : BlackKingStart;
    }

    public int RookStart(Color color, bool kingSide)
    {
        return color switch
        {
            Color.White => kingSide ? WhiteKingRookStart : WhiteQueenRookStart,
            _ => kingSide ? BlackKingRookStart : BlackQueenRookStart
        };
    }

    public int KingDestination(Color color, bool kingSide)
    {
        return Squares.Make(kingSide ? 6 : 2, color == Color.White ? 0 : 7);
    }

    public int RookDestination(Color color, bool kingSide)
    {
        return Squares.Make(kingSide ? 5 : 3, color == Color.White ? 0 : 7);
    }

    public bool Equals(CastlingGeometry other)
    {
        return WhiteKingStart == other.WhiteKingStart &&
               BlackKingStart == other.BlackKingStart &&
               WhiteKingRookStart == other.WhiteKingRookStart &&
               WhiteQueenRookStart == other.WhiteQueenRookStart &&
               BlackKingRookStart == other.BlackKingRookStart &&
               BlackQueenRookStart == other.BlackQueenRookStart;
    }

    public override bool Equals(object? obj)
    {
        return obj is CastlingGeometry other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(
            WhiteKingStart,
            BlackKingStart,
            WhiteKingRookStart,
            WhiteQueenRookStart,
            BlackKingRookStart,
            BlackQueenRookStart);
    }
}