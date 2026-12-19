namespace Chess.Engine;

public readonly struct CastlingGeometry(
    int whiteKingStart,
    int blackKingStart,
    int whiteKingRookStart,
    int whiteQueenRookStart,
    int blackKingRookStart,
    int blackQueenRookStart)
    : IEquatable<CastlingGeometry>
{
    public int WhiteKingStart { get; } = whiteKingStart;
    public int BlackKingStart { get; } = blackKingStart;
    public int WhiteKingRookStart { get; } = whiteKingRookStart;
    public int WhiteQueenRookStart { get; } = whiteQueenRookStart;
    public int BlackKingRookStart { get; } = blackKingRookStart;
    public int BlackQueenRookStart { get; } = blackQueenRookStart;

    public static CastlingGeometry Standard { get; } = new(
        4,
        60,
        7,
        0,
        63,
        56);

    public int KingStart(Color color)
    {
        return color.IsWhite() ? WhiteKingStart : BlackKingStart;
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
        return Squares.Make(kingSide ? 6 : 2, color.IsWhite() ? 0 : 7);
    }

    public int RookDestination(Color color, bool kingSide)
    {
        return Squares.Make(kingSide ? 5 : 3, color.IsWhite() ? 0 : 7);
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

    public static bool operator ==(CastlingGeometry left, CastlingGeometry right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(CastlingGeometry left, CastlingGeometry right)
    {
        return !(left == right);
    }
}
